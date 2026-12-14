using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GetXUidSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private AccountDataModel? _account = new()
    {
        Number = Defaults.AccountNumber,
        Uuid = Defaults.Uuid,
        DeviceId = Defaults.DeviceId,
        DevicePublicKey = Defaults.DevicePublicKey,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public GetXUidSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByUuidAsync(It.IsAny<string>()))
            .ReturnsAsync(() => _account);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Get x_uid should return the account's x_uid and the app id as strings")]
    public async Task Test1()
    {
        When("I get the x_uid");
        var response = await GetXUidAsync();

        Then("I expect the response to be ok with the following x_uid and app id");
        await response.ShouldBeOkWithResponseAsync(new TestGglXUidResponseViewModel
        {
            Result = "OK",
            Code = 0,
            Message = "",
            XUid = "1000000000000001",
            XAppId = "701804407732287",
        });
    }

    [Fact(DisplayName = "Get x_uid should return bad request when no account has the requestor id")]
    public async Task Test2()
    {
        Given("no account has the requestor id");
        _account = default;

        When("I get the x_uid");
        var response = await GetXUidAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AccountNotFound",
            "No account matches the supplied identity.");
    }

    #region Helpers

    private Task<HttpResponseMessage> GetXUidAsync()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/v1.0/auth/x_uid");
        request.Headers.TryAddWithoutValidation("Authorization", Defaults.Authorization);

        return _httpClient.SendAsync(request);
    }

    #endregion
}
