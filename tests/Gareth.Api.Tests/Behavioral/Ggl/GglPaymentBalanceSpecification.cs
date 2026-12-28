using Gareth.Api.Tests.TestModels.Ggl;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglPaymentBalanceSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Url = "http://localhost/v1.0/payment/balance";

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private string _authorization = GglHttpRequest.Signed(HttpMethod.Get, Url).Headers.GetValues("Authorization").Single();
    private readonly AccountDataModel? _account = TestDevice.Account;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Gems = 2800,
    };

    public GglPaymentBalanceSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByUuidAsync(It.IsAny<string>()))
            .ReturnsAsync(() => _account);
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Ggl payment balance should return the player's gems as free gems under entry")]
    public async Task Test1()
    {
        When("I get the payment balance");
        var response = await GetBalanceAsync();

        Then("I expect the response to be ok with the player's gems, none of them paid for");
        await response.ShouldBeOkWithResponseAsync(new TestGglEntryResponseViewModel<TestBalanceEntryViewModel>
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Entry = new TestBalanceEntryViewModel { BalanceChargeGem = 0, BalanceFreeGem = 2800, BalanceTotalGem = 2800 },
        });

        Then("I expect the player of the signing account to have been read");
        _gameDatabaseProviderMock.Verify(a => a.GetPlayerByNumberAsync(Defaults.AccountNumber), Times.Once());
    }

    [Fact(DisplayName = "Ggl payment balance should return a zero balance when the account has no player yet")]
    public async Task Test2()
    {
        Given("the account has not started the game yet");
        _player = default;

        When("I get the payment balance");
        var response = await GetBalanceAsync();

        Then("I expect a zero balance");
        await response.ShouldBeOkWithResponseAsync(new TestGglEntryResponseViewModel<TestBalanceEntryViewModel>
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Entry = new TestBalanceEntryViewModel { BalanceChargeGem = 0, BalanceFreeGem = 0, BalanceTotalGem = 0 },
        });
    }

    [Fact(DisplayName = "Ggl payment balance should return bad request when the request is not signed by the account it names")]
    public async Task Test3()
    {
        Given("the authorization header has no signature");
        _authorization = Defaults.Authorization;

        When("I get the payment balance");
        var response = await GetBalanceAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "SignatureInvalid",
            "The request is not signed with the device key of the account it names.");
    }

    #region Helpers

    private Task<HttpResponseMessage> GetBalanceAsync()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/v1.0/payment/balance");
        request.Headers.TryAddWithoutValidation("Authorization", _authorization);

        return _httpClient.SendAsync(request);
    }

    #endregion
}
