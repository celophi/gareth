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

    private PlayerDataModel? _player = new()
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

    [Fact(DisplayName = "A game request should be recorded in the request log with its normalized path and player id")]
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
}
