using Gareth.Api.Tests.TestModels.Ggl;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglAuthorizeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Url = "http://localhost/v1.0/auth/authorize";

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private string? _authorization = GglHttpRequest.Signed(HttpMethod.Post, Url).Headers.GetValues("Authorization").Single();
    private AccountDataModel? _account = TestDevice.Account;

    public GglAuthorizeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByUuidAsync(It.IsAny<string>()))
            .ReturnsAsync(() => _account);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Ggl authorize should return the uuid of the account that signed the request")]
    public async Task Test1()
    {
        When("I authorize");
        var response = await AuthorizeAsync();

        Then("I expect the response to be ok with the following uuid");
        await response.ShouldBeOkWithResponseAsync(new TestGglUuidResponseViewModel
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            Uuid = "a1b2c3d4e5f60718293a4b5c6d7e8f90",
        });
    }

    [Fact(DisplayName = "Ggl authorize should look up the account by the requestor id in the oauth header")]
    public async Task Test2()
    {
        When("I authorize");
        await AuthorizeAsync();

        Then("I expect the account to have been looked up by its uuid");
        _gameDatabaseProviderMock.Verify(a => a.GetAccountByUuidAsync("a1b2c3d4e5f60718293a4b5c6d7e8f90"), Times.Once());
    }

    [Fact(DisplayName = "Ggl authorize should return bad request when no account has the requestor id")]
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

    [Theory(DisplayName = "Ggl authorize should return bad request when the authorization header ")]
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

    [Theory(DisplayName = "Ggl authorize should return bad request when the request ")]
    [InlineData("is signed for another address", "http://other.example/v1.0/auth/authorize", GglHttpRequest.EmptyBodyHash)]
    [InlineData("is signed for another path", "http://localhost/v1.0/auth/initialize", GglHttpRequest.EmptyBodyHash)]
    [InlineData("is signed with the hash of another body", "http://localhost/v1.0/auth/authorize", "b3RoZXI=")]
    public async Task Test5(string _, string signedUrl, string bodyHash)
    {
        Given("a request whose signature covers something else");
        var signed = GglHttpRequest.Signed(HttpMethod.Post, signedUrl, bodyHash: bodyHash);
        _authorization = signed.Headers.GetValues("Authorization").Single();

        When("I authorize");
        var response = await AuthorizeAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "SignatureInvalid",
            "The request is not signed with the device key of the account it names.");
    }

    [Fact(DisplayName = "Ggl authorize should return bad request when the account's device key is another one")]
    public async Task Test6()
    {
        Given("the account has the key of another device");
        _account = TestDevice.Account with { DevicePublicKey = Defaults.DevicePublicKey };

        When("I authorize");
        var response = await AuthorizeAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "SignatureInvalid",
            "The request is not signed with the device key of the account it names.");
    }

    [Fact(DisplayName = "Ggl authorize should return bad request when the request names an account without a signature")]
    public async Task Test7()
    {
        Given("the authorization header has no signature");
        _authorization = Defaults.Authorization;

        When("I authorize");
        var response = await AuthorizeAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "SignatureInvalid",
            "The request is not signed with the device key of the account it names.");
    }

    [Theory(DisplayName = "Ggl authorize should answer when the client signed ")]
    [InlineData("the slash padded address it was patched with", "http://localhost/////////////////v1.0/auth/authorize", "http")]
    [InlineData("an https address, since a proxy can end TLS before the server", "http://localhost/v1.0/auth/authorize", "https")]
    public async Task Test8(string _, string url, string signedScheme)
    {
        When("I authorize");
        var response = await _httpClient.SendAsync(
            GglHttpRequest.Signed(HttpMethod.Post, url, signedScheme), TestContext.Current.CancellationToken);

        Then("I expect the response to be ok");
        response.ShouldBeOk();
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
