using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Friends;

public class OfflineSocialSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public OfflineSocialSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);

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

    [Theory(DisplayName = "Social calls should answer with nothing found, since a private server has no other players, when the client calls ")]
    [InlineData("/api/friend/gets", """{"code":0,"userProfiles":[]}""")]
    [InlineData("/api/friend/near", """{"code":0,"userProfiles":[]}""")]
    [InlineData("/api/friend/recommend", """{"code":0,"userProfiles":[]}""")]
    [InlineData("/api/friend/application/received", """{"code":0,"applications":[]}""")]
    [InlineData("/api/friend/application/sent", """{"code":0,"applications":[]}""")]
    [InlineData("/api/friend/search", """{"code":20000001,"userProfile":null}""")]
    [InlineData("/api/quest/multi/gets", """{"code":0,"rooms":[]}""")]
    [InlineData("/api/quest/multi/join", """{"code":11010001,"room":null}""")]
    [InlineData("/api/user/bridge", """{"code":0,"token":"","missions":[]}""")]
    public async Task Test1(string path, string expected)
    {
        When("I call the path");
        var response = await _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

        Then("I expect the empty answer");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetRawText().Should().Be(expected);
    }
}
