using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.RequestLog;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.RequestLog;

public class RecordRequestSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IRequestLogProvider> _requestLogProviderMock;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private AccountDataModel? _account = new()
    {
        Number = Defaults.AccountNumber,
        Uuid = Defaults.Uuid,
        DeviceId = Defaults.DeviceId,
        DevicePublicKey = Defaults.DevicePublicKey,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestClientIdRequestViewModel _request = new()
    {
        XUid = Defaults.XUid,
        Hdr = Defaults.Hdr,
    };

    public RecordRequestSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _requestLogProviderMock = webApplicationFactory.Mock<IRequestLogProvider>();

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

    [Fact(DisplayName = "A game request should be recorded with its normalized path, player id and decoded body")]
    public async Task Test1()
    {
        When("I get the client id through a slash padded path");
        await _httpClient.PostGameAsync(_httpClient.SlashPadded("/api/user/client/id"), _request, Defaults.XUid);

        Then("I expect the following request to have been recorded");
        _requestLogProviderMock.Verify(
            a => a.AppendAsync(ItShould.Be(
                new RequestLogDataModel
                {
                    At = Defaults.UtcNow,
                    Method = "POST",
                    Path = "/api/user/client/id",
                    StatusCode = 200,
                    PlayerId = "1000000000000001",
                    Body = """{"x_uid":"1000000000000001","hdr":"test-hdr"}""",
                },
                options => options.Excluding(entry => entry.Duration))),
            Times.Once());
    }

    [Fact(DisplayName = "A rejected game request should be recorded with its error status")]
    public async Task Test2()
    {
        Given("no account has the x_uid");
        _account = default;

        When("I get the client id");
        await _httpClient.PostGameAsync("/api/user/client/id", _request, Defaults.XUid);

        Then("I expect the request to have been recorded as a bad request");
        _requestLogProviderMock.Verify(
            a => a.AppendAsync(It.Is<RequestLogDataModel>(entry => entry.StatusCode == 400)),
            Times.Once());
    }

    [Fact(DisplayName = "An admin request should not be recorded in the request log")]
    public async Task Test3()
    {
        When("I get the server status");
        var request = new HttpRequestMessage(HttpMethod.Get, "/admin/status");
        request.Headers.Add("X-Admin-Key", Defaults.AdminKey);
        await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect no request to have been recorded");
        _requestLogProviderMock.Verify(a => a.AppendAsync(It.IsAny<RequestLogDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "A GGL request should be recorded without its body, because it carries device credentials")]
    public async Task Test4()
    {
        When("I send a GGL initialize with a device token");
        await _httpClient.PostAsync(
            "/v1.0/auth/initialize",
            new StringContent("""{"device_id":"secret-device","token":"secret-token"}""", System.Text.Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

        Then("I expect the request to have been recorded with a redacted body");
        _requestLogProviderMock.Verify(
            a => a.AppendAsync(It.Is<RequestLogDataModel>(entry =>
                entry.Path == "/v1.0/auth/initialize" && entry.Body == "(not recorded: GGL request)")),
            Times.Once());
    }

    [Fact(DisplayName = "A request should still succeed when the request log cannot be written")]
    public async Task Test5()
    {
        Given("the request log store fails");
        _requestLogProviderMock
            .Setup(a => a.AppendAsync(It.IsAny<RequestLogDataModel>()))
            .ThrowsAsync(new InvalidOperationException("request log unavailable"));

        When("I get the client id");
        var response = await _httpClient.PostGameAsync("/api/user/client/id", _request, Defaults.XUid);

        Then("I expect the request to succeed");
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    [Fact(DisplayName = "A request that is not a POST should be recorded without a body")]
    public async Task Test6()
    {
        When("I open the in-game web page");
        await _httpClient.GetAsync("/web/notice", TestContext.Current.CancellationToken);

        Then("I expect the request to have been recorded with no body");
        _requestLogProviderMock.Verify(
            a => a.AppendAsync(It.Is<RequestLogDataModel>(entry =>
                entry.Method == "GET" && entry.Path == "/web/notice" && entry.Body == null)),
            Times.Once());
    }

    [Fact(DisplayName = "A POST with an empty body should be recorded without a body")]
    public async Task Test7()
    {
        When("I post nothing to the supporter list");
        await PostRawAsync(string.Empty, "application/game-body");

        Then("I expect the request to have been recorded with no body");
        _requestLogProviderMock.Verify(
            a => a.AppendAsync(It.Is<RequestLogDataModel>(entry => entry.Path == SupporterPath && entry.Body == null)),
            Times.Once());
    }

    [Theory(DisplayName = "A POST should be recorded with its raw text when its body is ")]
    [InlineData("not a game body", "application/json")]
    [InlineData("marked as a game body but cannot be unpacked", "application/game-body")]
    public async Task Test8(string _, string contentType)
    {
        When("I post plain text to the supporter list");
        await PostRawAsync("""{"plain":true}""", contentType);

        Then("I expect the request to have been recorded with the text as sent");
        _requestLogProviderMock.Verify(
            a => a.AppendAsync(It.Is<RequestLogDataModel>(entry => entry.Path == SupporterPath && entry.Body == """{"plain":true}""")),
            Times.Once());
    }

    [Fact(DisplayName = "A POST with a long body should be recorded with its first 600 characters and an ellipsis")]
    public async Task Test9()
    {
        When("I post 700 characters to the supporter list");
        await PostRawAsync(new string('x', 700), "text/plain");

        Then("I expect the recorded body to be cut at 600 characters");
        _requestLogProviderMock.Verify(
            a => a.AppendAsync(It.Is<RequestLogDataModel>(entry =>
                entry.Path == SupporterPath && entry.Body == new string('x', 600) + "…")),
            Times.Once());
    }

    #region Helpers

    private const string SupporterPath = "/api/quest/supporter/gets";

    private Task<HttpResponseMessage> PostRawAsync(string body, string contentType)
    {
        var content = new StringContent(body);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);

        return _httpClient.PostAsync(SupporterPath, content, TestContext.Current.CancellationToken);
    }

    #endregion
}
