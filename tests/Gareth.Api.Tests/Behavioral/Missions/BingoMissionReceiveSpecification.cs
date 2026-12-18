using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Missions;

public class BingoMissionReceiveSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private readonly TestBingoMissionReceiveRequestViewModel _request = new()
    {
        MasterBingoMissionSheetId = 8003020001,
        Hdr = Defaults.Hdr,
    };

    public BingoMissionReceiveSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Bingo mission receive should give nothing when the player opens the bingo sheet, since missions are not counted")]
    public async Task Test1()
    {
        When("I open the bingo sheet, as the tutorial after 1-9 makes every player do");
        var response = await _httpClient.PostGameAsync("/api/bingomission/receive", _request, Defaults.PlayerId);

        Then("I expect success, with every list empty and nothing null, so the game stays on the sheet");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.ShouldContainNoNulls();
        body.GetProperty("updatedMissions").GetArrayLength().Should().Be(0);
        body.GetProperty("updatedPoints").GetArrayLength().Should().Be(0);
        body.GetProperty("updatedBingoMissionSheets").GetArrayLength().Should().Be(0);
        body.GetProperty("reward").GetProperty("items").GetArrayLength().Should().Be(0);
        body.GetProperty("rewardMission").GetProperty("items").GetArrayLength().Should().Be(0);
    }
}
