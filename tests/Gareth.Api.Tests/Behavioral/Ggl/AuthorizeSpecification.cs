using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class AuthorizeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private string? _authorization = Defaults.Authorization;
    private AccountDataModel? _account = new()
    {
        Number = Defaults.AccountNumber,
        Uuid = Defaults.Uuid,
        DeviceId = Defaults.DeviceId,
        DevicePublicKey = Defaults.DevicePublicKey,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public AuthorizeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByUuidAsync(It.IsAny<string>()))
            .ReturnsAsync(() => _account);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Authorize should return the uuid of the account that signed the request")]
    public async Task Test1()
    {
        When("I authorize");
        var response = await AuthorizeAsync();

        Then("I expect the response to be ok with the following uuid");
        await response.ShouldBeOkWithResponseAsync(new TestGglUuidResponseViewModel
        {
            Result = "OK",
            Code = 0,
            Message = "",
            Uuid = "a1b2c3d4e5f60718293a4b5c6d7e8f90",
        });
    }

    [Fact(DisplayName = "Authorize should look up the account by the requestor id in the oauth header")]
    public async Task Test2()
    {
        When("I authorize");
        await AuthorizeAsync();

        Then("I expect the account to have been looked up by its uuid");
        _gameDatabaseProviderMock.Verify(a => a.GetAccountByUuidAsync("a1b2c3d4e5f60718293a4b5c6d7e8f90"), Times.Once());
    }

    [Fact(DisplayName = "Authorize should return bad request when no account has the requestor id")]
    public async Task Test3()
    {
        Given("no account has the requestor id");
        _account = default;

        When("I authorize");
        var response = await AuthorizeAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AccountNotFound",
            "No account matches the supplied identity.");
    }

    [Theory(DisplayName = "Authorize should return bad request when the authorization header ")]
    [InlineData("is missing", null)]
    [InlineData("is not oauth", "Bearer a1b2c3d4e5f60718293a4b5c6d7e8f90")]
    [InlineData("has no requestor id", "OAuth oauth_consumer_key=\"701804407732287\"")]
    public async Task Test4(string _, string? authorization)
    {
        Given("the authorization header does not name an account");
        _authorization = authorization;

        When("I authorize");
        var response = await AuthorizeAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "RequestorMissing",
            "The request does not name an account. The OAuth header must carry xoauth_requestor_id.");
    }

    #region Helpers

    private Task<HttpResponseMessage> AuthorizeAsync()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/v1.0/auth/authorize") { Content = new ByteArrayContent([]) };

        if (_authorization is not null)
        {
            request.Headers.TryAddWithoutValidation("Authorization", _authorization);
        }

        return _httpClient.SendAsync(request);
    }

    #endregion
}
