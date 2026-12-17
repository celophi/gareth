using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Protocol;

public class GameSignatureSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Path = "/api/title/start";
    private const string SignatureInvalid = "The request is not signed with the device key of the account it names.";
    private const string RequestExpired =
        "The request is too old, or its clock is wrong. Go back to the title screen to set the game's clock again.";

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private AccountDataModel? _account = TestDevice.Account;

    private readonly PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestTitleStartRequestViewModel _request = new()
    {
        DummyParameter = 0,
        Language = 2,
        Hdr = Defaults.Hdr,
    };

    public GameSignatureSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _account);

        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

        _responseSigningProviderMock = webApplicationFactory.Mock<IResponseSigningProvider>();
        _responseSigningProviderMock
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);

        _timeProviderMock = webApplicationFactory.Mock<TimeProvider>();
        _timeProviderMock
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "A game request should be answered when the account's device signed it")]
    public async Task Test1()
    {
        When("I send a signed request");
        var response = await SendAsync(SignedRequest());

        Then("I expect the response to be ok");
        response.ShouldBeOk();

        Then("I expect the key of the account the player id names to have been used");
        _gameDatabaseProviderMock.Verify(a => a.GetAccountByNumberAsync(1), Times.Once());
    }

    [Theory(DisplayName = "A game request should be rejected and read no player when its signature ")]
    [InlineData("is missing", null)]
    [InlineData("is empty", "")]
    [InlineData("is the one the client sends before it has a key", "s-none")]
    [InlineData("is not base64", "***")]
    [InlineData("is base64 of something else", "AAAA")]
    public async Task Test2(string _, string? signature)
    {
        Given("a request without a usable signature");
        var request = SignedRequest();
        request.ReplaceHeader("x-signature", signature);

        When("I send the request");
        var response = await SendAsync(request);

        Then("I expect the signature to be rejected before any player is read");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("SignatureInvalid", SignatureInvalid);
        _gameDatabaseProviderMock.Verify(a => a.GetPlayerByNumberAsync(It.IsAny<long>()), Times.Never());
    }

    [Theory(DisplayName = "A game request should be rejected when this was changed after it was signed: ")]
    [InlineData("the player id", "x-player-id", "1000002")]
    [InlineData("the client version", "x-client-version", "1.13.2")]
    [InlineData("the asset version", "x-asset-version", "00000000000000000000000000000000")]
    [InlineData("the timestamp", "x-client-timestamp", "1797154201")]
    [InlineData("the message id", "x-msgid", "1")]
    public async Task Test3(string _, string header, string value)
    {
        Given("a signed request with a header changed afterwards");
        var request = SignedRequest();
        request.ReplaceHeader(header, value);

        When("I send the request");
        var response = await SendAsync(request);

        Then("I expect the signature to be rejected");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("SignatureInvalid", SignatureInvalid);
    }

    [Fact(DisplayName = "A game request should be rejected when its body was changed after it was signed")]
    public async Task Test4()
    {
        Given("a signed request with another body");
        var request = SignedRequest();
        request.Content = new ByteArrayContent([1, 2, 3]);

        When("I send the request");
        var response = await SendAsync(request);

        Then("I expect the signature to be rejected");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("SignatureInvalid", SignatureInvalid);
    }

    [Theory(DisplayName = "A game request should be rejected when the account's stored key ")]
    [InlineData("is another device's", Defaults.DevicePublicKey)]
    [InlineData("is the placeholder of an account imported without one", "-----BEGIN PUBLIC KEY-----\nimported, key not verified\n-----END PUBLIC KEY-----")]
    public async Task Test5(string _, string devicePublicKey)
    {
        Given("the account has a key that did not sign the request");
        _account = TestDevice.Account with { DevicePublicKey = devicePublicKey };

        When("I send a signed request");
        var response = await SendAsync(SignedRequest());

        Then("I expect the signature to be rejected");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("SignatureInvalid", SignatureInvalid);
    }

    [Fact(DisplayName = "A game request should be rejected when no account has its player id")]
    public async Task Test6()
    {
        Given("no account has the player id");
        _account = null;

        When("I send a signed request");
        var response = await SendAsync(SignedRequest());

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AccountNotFound",
            "No account matches the supplied identity.");
    }

    [Theory(DisplayName = "A game request should be answered when its clock is off by exactly five minutes ")]
    [InlineData("behind", "1797153900")]
    [InlineData("ahead", "1797154500")]
    public async Task Test7(string _, string timestamp)
    {
        When("I send a request signed at that time");
        var response = await SendAsync(SignedRequest(timestamp));

        Then("I expect the response to be ok");
        response.ShouldBeOk();
    }

    [Theory(DisplayName = "A game request should be rejected when its timestamp ")]
    [InlineData("is more than five minutes old", "1797153899")]
    [InlineData("is more than five minutes ahead", "1797154501")]
    [InlineData("is not a number", "now")]
    [InlineData("is empty", "")]
    [InlineData("is beyond the calendar", "999999999999999")]
    public async Task Test8(string _, string timestamp)
    {
        When("I send a request signed with that timestamp");
        var response = await SendAsync(SignedRequest(timestamp));

        Then("I expect the request to have expired");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("RequestExpired", RequestExpired);
    }

    [Theory(DisplayName = "A game request should be rejected when it was received before and is sent again to ")]
    [InlineData("the same path", Path)]
    [InlineData("another path", "/api/user/gets")]
    public async Task Test9(string _, string path)
    {
        Given("the server answered a signed request");
        var request = SignedRequest();
        var copy = await request.CopyAsync();
        copy.RequestUri = new Uri(path, UriKind.Relative);
        (await SendAsync(request)).ShouldBeOk();

        When("I send the same request again");
        var response = await SendAsync(copy);

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "RequestRepeated",
            "The request was already received. Each request is accepted once.");
    }

    [Theory(DisplayName = "An unsigned request should be rejected before routing can tell whether the path exists, for ")]
    [InlineData("an unknown path", "/api/unknown")]
    [InlineData("a path in upper case", "/API/title/start")]
    [InlineData("a percent encoded path", "/%61pi/title/start")]
    [InlineData("a slash padded path", "/////api/title/start")]
    public async Task Test10(string _, string path)
    {
        Given("a request that names a player and has no signature");
        var request = new HttpRequestMessage(HttpMethod.Post, $"http://localhost{path}") { Content = new ByteArrayContent([]) };
        request.Headers.Add("x-player-id", Defaults.PlayerId);

        When("I send the request");
        var response = await SendAsync(request);

        Then("I expect the signature to be rejected");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("SignatureInvalid", SignatureInvalid);
    }

    [Fact(DisplayName = "A signed request to a path the server does not have should return not found")]
    public async Task Test11()
    {
        When("I send a signed request to an unknown path");
        var response = await SendAsync(GameHttpRequest.Signed("/api/unknown", _request, Defaults.PlayerId));

        Then("I expect not found");
        response.ShouldBeNotFound();
    }

    #region Helpers

    private HttpRequestMessage SignedRequest(string timestamp = "1797154200") =>
        GameHttpRequest.Signed(Path, _request, Defaults.PlayerId, timestamp);

    private Task<HttpResponseMessage> SendAsync(HttpRequestMessage request) =>
        _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

    #endregion
}
