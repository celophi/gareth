using System.Globalization;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Missions;

public class MissionGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private DateTimeOffset _now = Defaults.UtcNow;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        RankLevel = 3,
        QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ClearedChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 60 }],
    };

    private readonly TestDummyParameterRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public MissionGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);
        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpMissions();

        _responseSigningProviderMock = webApplicationFactory.Mock<IResponseSigningProvider>();
        _responseSigningProviderMock
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);

        _timeProviderMock = webApplicationFactory.Mock<TimeProvider>();
        _timeProviderMock
            .Setup(a => a.GetUtcNow())
            .Returns(() => _now);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Mission gets should send every open mission with its progress, and the cells of the first bingo sheet")]
    public async Task Test1()
    {
        When("I get the missions as a rank 3 player who has cleared 1-9");
        var missions = await GetMissionsAsync();

        Then("I expect the rank, the cleared chapter and today's login counted, and no locked, closed or later-sheet missions");
        missions.Should().Contain([
            (LoginSevenId, 1, (int)MissionStatus.Progress),
            (RankFiveId, 3, (int)MissionStatus.Progress),
            (ChapterClearId, 1, (int)MissionStatus.Clear),
            (DailyQuestClearId, 0, (int)MissionStatus.Progress),
            (FirstCellMissionId, 0, (int)MissionStatus.Progress),
        ]);
        missions.Select(mission => mission.Id).Should().NotContain([LoginFourteenId, ClosedMissionId, SecondCellMissionId]);
        missions.Select(mission => mission.Id).Should().Contain(Enumerable.Range(0, 9).Select(cell => FirstCellMissionId + cell));

        Then("I expect the counted missions and the day saved");
        _player.Missions.Should().Contain(Record(RankFiveId, 3, MissionStatus.Progress));
        _player.Missions.Should().Contain(Record(ChapterClearId, 1, MissionStatus.Clear));
        _player.MissionsSeenAt.Should().Be(Defaults.UtcNow.ToUnixTimeSeconds());
    }

    [Fact(DisplayName = "Mission gets should count one login on the first call of a game day, and no more on later calls that day")]
    public async Task Test2()
    {
        Given("the missions got once today");
        await GetMissionsAsync();

        When("I get the missions again later the same game day");
        _now = Defaults.UtcNow.AddHours(2);
        var sameDay = await GetMissionsAsync();

        Then("I expect one login");
        sameDay.Should().Contain((LoginSevenId, 1, (int)MissionStatus.Progress));
    }

    [Fact(DisplayName = "Mission gets should count another login on the first call of the next game day")]
    public async Task Test3()
    {
        Given("the missions got twice on one game day");
        await GetMissionsAsync();
        _now = Defaults.UtcNow.AddHours(2);
        await GetMissionsAsync();

        When("I get the missions again after the 4 am day change in the Americas");
        _now = new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
        var nextDay = await GetMissionsAsync();

        Then("I expect two logins");
        nextDay.Should().Contain((LoginSevenId, 2, (int)MissionStatus.Progress));
    }

    [Fact(DisplayName = "Mission gets should reset the daily missions when a new game day starts")]
    public async Task Test4()
    {
        Given("a daily mission cleared yesterday and not received");
        _player = _player with
        {
            Missions = [Record(DailyQuestClearId, 1, MissionStatus.Clear), Record(LoginSevenId, 4, MissionStatus.Progress)],
            MissionsSeenAt = Defaults.UtcNow.AddDays(-1).ToUnixTimeSeconds(),
        };

        When("I get the missions today");
        var missions = await GetMissionsAsync();

        Then("I expect the daily mission back to zero and the login count up by one");
        missions.Should().Contain((DailyQuestClearId, 0, (int)MissionStatus.Progress));
        missions.Should().Contain((LoginSevenId, 5, (int)MissionStatus.Progress));
        _player.Missions.Select(mission => mission.MasterMissionId).Should().NotContain(DailyQuestClearId);
    }

    [Fact(DisplayName = "Mission gets should send received missions and the next step of their chain, carrying the count over")]
    public async Task Test5()
    {
        Given("the 7-day login mission received after 9 logins, seen today");
        _player = _player with
        {
            Missions = [Record(LoginSevenId, 9, MissionStatus.Received), Record(LoginFourteenId, 9, MissionStatus.Progress)],
            MissionsSeenAt = Defaults.UtcNow.ToUnixTimeSeconds(),
        };

        When("I get the missions");
        var missions = await GetMissionsAsync();

        Then("I expect the received mission capped at its goal and the 14-day mission at 9");
        missions.Should().Contain((LoginSevenId, 7, (int)MissionStatus.Received));
        missions.Should().Contain((LoginFourteenId, 9, (int)MissionStatus.Progress));
    }

    [Fact(DisplayName = "Mission gets should move to the next bingo sheet once the first has all eight lines")]
    public async Task Test6()
    {
        Given("the first sheet complete");
        _player = _player with { BingoSheets = [new BingoSheetDataModel { MasterBingoMissionSheetId = FirstSheetId, LineCount = 8 }] };

        When("I get the missions");
        var missions = await GetMissionsAsync();

        Then("I expect the second sheet's cells instead of the first's");
        missions.Select(mission => mission.Id).Should().Contain(SecondCellMissionId).And.NotContain(FirstCellMissionId);
    }

    [Fact(DisplayName = "Mission gets should send a bingo cell whose tower season is not open yet, when the season open now has the same floor")]
    public async Task Test7()
    {
        Given("a cell asking for a floor of the tower season that opens tomorrow");
        _masterDataProviderMock.SetUpTowerCellOfNextSeason();

        When("I get the missions");
        var missions = await GetMissionsAsync();

        Then("I expect the cell sent with no progress, so the game shows it instead of a blank tile");
        missions.Should().Contain((FirstCellMissionId, 0, (int)MissionStatus.Progress));
    }

    [Fact(DisplayName = "Mission gets should show the days a login cell counted while the player was on an earlier bingo sheet")]
    public async Task Test8()
    {
        Given("a login cell on the second sheet, two logins on the first, and the first sheet then completed");
        _masterDataProviderMock.SetUpLoginCellOnSecondSheet();
        await GetMissionsAsync();
        _now = _now.AddDays(1);
        await GetMissionsAsync();
        _player = _player with { BingoSheets = [new BingoSheetDataModel { MasterBingoMissionSheetId = FirstSheetId, LineCount = 8 }] };

        When("I get the missions");
        var missions = await GetMissionsAsync();

        Then("I expect both days on the login cell");
        missions.Should().Contain((SecondCellMissionId, 2, (int)MissionStatus.Progress));
    }

    private async Task<List<(long Id, int Progress, int Status)>> GetMissionsAsync()
    {
        var response = await _httpClient.SendAsync(GameHttpRequest.Signed(
            "/api/mission/gets", _request, Defaults.PlayerId, _now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)));
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.ShouldContainNoNulls();

        return [.. body.GetProperty("missions").EnumerateArray().Select(mission => (
            mission.GetProperty("masterMissionId").GetInt64(),
            mission.GetProperty("progress").GetInt32(),
            mission.GetProperty("status").GetInt32()))];
    }
}
