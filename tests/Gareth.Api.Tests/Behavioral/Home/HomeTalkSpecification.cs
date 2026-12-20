using System.Text.Json;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Home;

public class HomeTalkSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        MissionsSeenAt = Defaults.UtcNow.ToUnixTimeSeconds(),
    };

    private readonly TestDummyParameterRequestViewModel _request = new() { Hdr = Defaults.Hdr };

    public HomeTalkSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback((PlayerDataModel saved) => _player = saved)
            .ReturnsAsync(PlayerSave.Saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpMissions();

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

    [Fact(DisplayName = "Home talk should count the talk toward the talk missions and send their new progress")]
    public async Task Test1()
    {
        When("I talk to someone at home");
        var response = await TalkAsync();

        Then("I expect the talk mission at 1 of 3");
        var json = await response.ReadGameJsonAsync();
        json.ShouldContainNoNulls();
        MissionsOf(json).Should().Contain((TalkAtHomeMissionId, 1, (int)MissionStatus.Progress));

        Then("I expect the count saved");
        _player.Missions.Should().ContainEquivalentOf(Record(TalkAtHomeMissionId, 1, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Home talk should not count or send the talk mission when it was received")]
    public async Task Test2()
    {
        Given("a received talk mission");
        _player = _player with { Missions = [Record(TalkAtHomeMissionId, 3, MissionStatus.Received)] };

        When("I talk to someone at home");
        var response = await TalkAsync();

        Then("I expect the talk mission left out");
        MissionsOf(await response.ReadGameJsonAsync()).Select(mission => mission.Id).Should().NotContain(TalkAtHomeMissionId);
    }

    #region Helpers

    private static List<(long Id, int Progress, int Status)> MissionsOf(JsonElement json) =>
        [.. json.GetProperty("missions").EnumerateArray().Select(mission => (
            mission.GetProperty("masterMissionId").GetInt64(),
            mission.GetProperty("progress").GetInt32(),
            mission.GetProperty("status").GetInt32()))];

    private async Task<HttpResponseMessage> TalkAsync()
    {
        var response = await _httpClient.PostGameAsync("/api/home/talk", _request, Defaults.PlayerId);
        response.ShouldBeOk();

        return response;
    }

    #endregion
}
