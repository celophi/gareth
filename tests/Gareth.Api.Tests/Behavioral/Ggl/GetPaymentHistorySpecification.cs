using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GetPaymentHistorySpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Url = "http://localhost/v1.0/payment/history";

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _database;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public GetPaymentHistorySpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _database = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _database.Setup(database => database.GetAccountByUuidAsync(It.IsAny<string>()))
            .ReturnsAsync(() => TestDevice.Account);
        _database.Setup(database => database.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

        webApplicationFactory.Mock<TimeProvider>()
            .Setup(time => time.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Get payment history should return an empty page with the requested pagination")]
    [InlineData(0, 20)]
    [InlineData(40, 10)]
    public async Task Test1(int offset, int limit)
    {
        When("I get a page of the payment history");
        var response = await GetHistoryAsync(offset, limit);

        Then("I expect the response to be ok with no transactions and no next page");
        await response.ShouldBeOkWithJsonAsync(
            $$$"""{"result":"OK","code":0,"message":"","entry":{"offset":{{{offset}}},"limit":{{{limit}}},"has_next":false,"transactions":[]}}""");

        Then("I expect only the signing account's player to have been read");
        _database.Verify(database => database.GetPlayerByNumberAsync(Defaults.AccountNumber), Times.Once());
    }

    [Theory(DisplayName = "Get payment history should refuse invalid pagination")]
    [InlineData("?offset=-1&limit=20")]
    [InlineData("?offset=abc&limit=20")]
    [InlineData("?offset=0&limit=0")]
    [InlineData("?offset=0&limit=-1")]
    public async Task Test2(string query)
    {
        When("I get the payment history with invalid pagination");
        var response = await _httpClient.GetAsync($"/v1.0/payment/history{query}", TestContext.Current.CancellationToken);

        Then("I expect the request to be refused");
        response.ShouldHaveStatusCode(System.Net.HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "Get payment history should page through recent crystal spending, newest first")]
    public async Task Test3()
    {
        Given("two recent spends and one older than three months");
        _player = _player! with
        {
            GemSpends =
            [
                new GemSpendDataModel { Amount = 300, Purpose = "Lottery 123", SpentAt = new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds() },
                new GemSpendDataModel { Amount = 30, Purpose = "A stamina refill", SpentAt = new DateTimeOffset(2026, 12, 13, 9, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds() },
                new GemSpendDataModel { Amount = 50, Purpose = "Old spend", SpentAt = new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds() },
            ],
        };

        When("I get the first and second pages");
        var first = await GetHistoryAsync(0, 1);
        var second = await GetHistoryAsync(1, 1);

        Then("I expect the newer free-crystal debit first, followed by the other recent debit");
        await first.ShouldBeOkWithJsonAsync(
            """{"result":"OK","code":0,"message":"","entry":{"offset":0,"limit":1,"has_next":true,"transactions":[{"transaction_type":"1","date":"2026-12-13T09:00:00Z","reason":"A stamina refill","balance_change_charge":"0","balance_change_free":"30"}]}}""");
        await second.ShouldBeOkWithJsonAsync(
            """{"result":"OK","code":0,"message":"","entry":{"offset":1,"limit":1,"has_next":false,"transactions":[{"transaction_type":"1","date":"2026-12-12T10:00:00Z","reason":"Lottery 123","balance_change_charge":"0","balance_change_free":"300"}]}}""");
    }

    [Fact(DisplayName = "Get payment history should reject an unsigned request")]
    public async Task Test4()
    {
        When("I get the payment history without the account signature");
        var response = await _httpClient.GetAsync("/v1.0/payment/history?offset=0&limit=20", TestContext.Current.CancellationToken);

        Then("I expect the history request to fail");
        response.ShouldHaveStatusCode(System.Net.HttpStatusCode.BadRequest);
        _database.Verify(database => database.GetPlayerByNumberAsync(It.IsAny<long>()), Times.Never());
    }

    private Task<HttpResponseMessage> GetHistoryAsync(int offset, int limit) =>
        _httpClient.SendAsync(
            GglHttpRequest.Signed(HttpMethod.Get, $"{Url}?offset={offset}&limit={limit}"),
            TestContext.Current.CancellationToken);
}
