using Gareth.Api.Tests.TestModels.Ggl;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Ggl;

public class GglXUidSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Url = "http://localhost/v1.0/auth/x_uid";

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private string _authorization = GglHttpRequest.Signed(HttpMethod.Get, Url).Headers.GetValues("Authorization").Single();
    private AccountDataModel? _account = TestDevice.Account;

    public GglXUidSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByUuidAsync(It.IsAny<string>()))
            .ReturnsAsync(() => _account);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Ggl x uid should return the account's x_uid and the app id as strings")]
    public async Task Test1()
    {
        When("I get the x_uid");
        var response = await GetXUidAsync();

        Then("I expect the response to be ok with the following x_uid and app id");
        await response.ShouldBeOkWithResponseAsync(new TestGglXUidResponseViewModel
        {
            Result = "OK",
            Code = 0,
            Message = string.Empty,
            XUid = "1000000000000001",
            XAppId = "701804407732287",
        });
    }

    [Fact(DisplayName = "Ggl x uid should return bad request when no account has the requestor id")]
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

    [Theory(DisplayName = "Ggl x uid should return bad request when the request ")]
    [InlineData("is signed for another address", "http://other.example/v1.0/auth/x_uid", GglHttpRequest.EmptyBodyHash)]
    [InlineData("is signed for another path", "http://localhost/v1.0/auth/initialize", GglHttpRequest.EmptyBodyHash)]
    [InlineData("is signed with the hash of another body", "http://localhost/v1.0/auth/x_uid", "b3RoZXI=")]
    public async Task Test3(string _, string signedUrl, string bodyHash)
    {
        Given("a request whose signature covers something else");
        var signed = GglHttpRequest.Signed(HttpMethod.Get, signedUrl, bodyHash: bodyHash);
        _authorization = signed.Headers.GetValues("Authorization").Single();

        When("I get the x_uid");
        var response = await GetXUidAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "SignatureInvalid",
            "The request is not signed with the device key of the account it names.");
    }

    [Fact(DisplayName = "Ggl x uid should return bad request when the account's device key is another one")]
    public async Task Test4()
    {
        Given("the account has the key of another device");
        _account = TestDevice.Account with { DevicePublicKey = Defaults.DevicePublicKey };

        When("I get the x_uid");
        var response = await GetXUidAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "SignatureInvalid",
            "The request is not signed with the device key of the account it names.");
    }

    [Fact(DisplayName = "Ggl x uid should return bad request when the request names an account without a signature")]
    public async Task Test5()
    {
        Given("the authorization header has no signature");
        _authorization = Defaults.Authorization;

        When("I get the x_uid");
        var response = await GetXUidAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "SignatureInvalid",
            "The request is not signed with the device key of the account it names.");
    }

    #region Helpers

    private Task<HttpResponseMessage> GetXUidAsync()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/v1.0/auth/x_uid");
        request.Headers.TryAddWithoutValidation("Authorization", _authorization);

        return _httpClient.SendAsync(request);
    }

    #endregion
}
