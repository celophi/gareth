using Gareth.Api.Tests.TestModels.Ggl;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglPaymentHistorySpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Url = "http://localhost/v1.0/payment/history";

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _databaseMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public GglPaymentHistorySpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _databaseMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _databaseMock.Setup(database => database.GetAccountByUuidAsync(It.IsAny<string>()))
            .ReturnsAsync(() => TestDevice.Account);
        _databaseMock.Setup(database => database.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

        webApplicationFactory.Mock<TimeProvider>()
            .Setup(time => time.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = webApplicationFactory.CreateClient();
    }

    private PlayerDataModel WithSpends() => _player! with
    {
        GemSpends =
        [
            new GemSpendDataModel { Amount = 300, Purpose = "A harvest", SpentAt = new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds() },
            new GemSpendDataModel { Amount = 30, Purpose = "A stamina refill", SpentAt = new DateTimeOffset(2026, 12, 13, 9, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds() },
            new GemSpendDataModel { Amount = 50, Purpose = "A shop exchange", SpentAt = new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds() },
        ],
    };

    private Task<HttpResponseMessage> GetHistoryAsync(int offset, int limit) =>
        _httpClient.SendAsync(
            GglHttpRequest.Signed(HttpMethod.Get, $"{Url}?offset={offset}&limit={limit}"),
            TestContext.Current.CancellationToken);

    [Theory(DisplayName = "Ggl payment history should return an empty page with the requested pagination when ")]
    [InlineData("the first page is asked for", 0, 20)]
    [InlineData("a later page is asked for", 40, 10)]
    public async Task Test1(string _, int offset, int limit)
    {
        When("I get a page of the payment history");
        var response = await GetHistoryAsync(offset, limit);

        Then("I expect the response to be ok with no transactions and no next page");
        await response.ShouldBeOkWithResponseAsync(new TestGglEntryResponseViewModel<TestTransactionHistoryEntryViewModel>
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Entry = new() { Offset = offset, Limit = limit, HasNext = false, Transactions = [] },
        });

        Then("I expect only the signing account's player to have been read");
        _databaseMock.Verify(database => database.GetPlayerByNumberAsync(Defaults.AccountNumber), Times.Once());
    }

    [Theory(DisplayName = "Ggl payment history should refuse the page when ")]
    [InlineData("the offset is negative", "?offset=-1&limit=20", "Offset -1 and limit 20 make no page.")]
    [InlineData("the offset is not a number", "?offset=abc&limit=20", "The offset 'abc' is not a whole number.")]
    [InlineData("the limit is zero", "?offset=0&limit=0", "Offset 0 and limit 0 make no page.")]
    [InlineData("the limit is negative", "?offset=0&limit=-1", "Offset 0 and limit -1 make no page.")]
    [InlineData("the limit is not a number", "?offset=0&limit=ten", "The limit 'ten' is not a whole number.")]
    public async Task Test2(string _, string query, string details)
    {
        When("I get the payment history with that page");
        var response = await _httpClient.SendAsync(GglHttpRequest.Signed(HttpMethod.Get, $"{Url}{query}"), TestContext.Current.CancellationToken);

        Then("I expect the page refused by name");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PaymentHistoryPageInvalid",
            "The usage log page is invalid. The offset must be 0 or more and the limit 1 or more.",
            details);
    }

    [Fact(DisplayName = "Ggl payment history should start with the newest recent spend and say there is another page")]
    public async Task Test3()
    {
        Given("two recent spends and one older than three months");
        _player = WithSpends();

        When("I get the first page of one");
        var response = await GetHistoryAsync(0, 1);

        Then("I expect the newer free-crystal debit, and a next page");
        await response.ShouldBeOkWithResponseAsync(new TestGglEntryResponseViewModel<TestTransactionHistoryEntryViewModel>
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Entry = new()
            {
                Offset = 0,
                Limit = 1,
                HasNext = true,
                Transactions =
                [
                    new()
                    {
                        TransactionType = "1",
                        Date = "2026-12-13T09:00:00Z",
                        Reason = "A stamina refill",
                        BalanceChangeCharge = "0",
                        BalanceChangeFree = "30",
                    },
                ],
            },
        });
    }

    [Fact(DisplayName = "Ggl payment history should end with the older recent spend and leave out spends older than three months")]
    public async Task Test4()
    {
        Given("two recent spends and one older than three months");
        _player = WithSpends();

        When("I get the second page of one");
        var response = await GetHistoryAsync(1, 1);

        Then("I expect the older recent debit, and no next page");
        await response.ShouldBeOkWithResponseAsync(new TestGglEntryResponseViewModel<TestTransactionHistoryEntryViewModel>
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Entry = new()
            {
                Offset = 1,
                Limit = 1,
                HasNext = false,
                Transactions =
                [
                    new()
                    {
                        TransactionType = "1",
                        Date = "2026-12-12T10:00:00Z",
                        Reason = "A harvest",
                        BalanceChangeCharge = "0",
                        BalanceChangeFree = "300",
                    },
                ],
            },
        });
    }

    [Fact(DisplayName = "Ggl payment history should reject an unsigned request")]
    public async Task Test5()
    {
        When("I get the payment history without the account signature");
        var response = await _httpClient.GetAsync("/v1.0/payment/history?offset=0&limit=20", TestContext.Current.CancellationToken);

        Then("I expect the request refused for naming no account, and no player read");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "RequestorMissing",
            "The request does not name an account. The OAuth header must carry xoauth_requestor_id.");
        _databaseMock.Verify(database => database.GetPlayerByNumberAsync(It.IsAny<long>()), Times.Never());
    }

    [Fact(DisplayName = "Ggl payment history should start at the newest spend and show up to twenty when the game asks for no page")]
    public async Task Test6()
    {
        Given("two recent spends and one older than three months");
        _player = WithSpends();

        When("I get the payment history without an offset or a limit");
        var response = await _httpClient.SendAsync(GglHttpRequest.Signed(HttpMethod.Get, Url), TestContext.Current.CancellationToken);

        Then("I expect both recent debits, newest first, on a page of twenty from the start");
        await response.ShouldBeOkWithResponseAsync(new TestGglEntryResponseViewModel<TestTransactionHistoryEntryViewModel>
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Entry = new()
            {
                Offset = 0,
                Limit = 20,
                HasNext = false,
                Transactions =
                [
                    new()
                    {
                        TransactionType = "1",
                        Date = "2026-12-13T09:00:00Z",
                        Reason = "A stamina refill",
                        BalanceChangeCharge = "0",
                        BalanceChangeFree = "30",
                    },
                    new()
                    {
                        TransactionType = "1",
                        Date = "2026-12-12T10:00:00Z",
                        Reason = "A harvest",
                        BalanceChangeCharge = "0",
                        BalanceChangeFree = "300",
                    },
                ],
            },
        });
    }

    [Fact(DisplayName = "Ggl payment history should return an empty page for an account with no player yet")]
    public async Task Test7()
    {
        Given("an account that has not made a player yet");
        _player = null;

        When("I get the first page of the payment history");
        var response = await GetHistoryAsync(0, 20);

        Then("I expect an empty page");
        await response.ShouldBeOkWithResponseAsync(new TestGglEntryResponseViewModel<TestTransactionHistoryEntryViewModel>
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Entry = new() { Offset = 0, Limit = 20, HasNext = false, Transactions = [] },
        });
    }
}
