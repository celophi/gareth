using Gareth.Api.Tests.TestModels.Missions;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Missions;

public class BingoMissionReceiveSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        MissionsSeenAt = Defaults.UtcNow.ToUnixTimeSeconds(),
    };

    private readonly TestBingoMissionReceiveRequestViewModel _request = new()
    {
        MasterBingoMissionSheetId = FirstSheetId,
        Hdr = Defaults.Hdr,
    };

    public BingoMissionReceiveSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpMissions();



        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Bingo mission receive should give nothing when no cell is cleared, as when the 1-9 tutorial opens the sheet")]
    public async Task Test1()
    {
        When("I open the bingo sheet with nothing cleared");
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

    [Fact(DisplayName = "Bingo mission receive should receive the cleared cells, count the full lines and pay the first line's reward")]
    public async Task Test2()
    {
        Given("the top row of the first sheet cleared, and the middle cell cleared");
        _player = _player with
        {
            Missions =
            [
                Record(FirstCellMissionId, 3, MissionStatus.Clear),
                Record(FirstCellMissionId + 1, 3, MissionStatus.Clear),
                Record(FirstCellMissionId + 2, 3, MissionStatus.Clear),
                Record(FirstCellMissionId + 4, 3, MissionStatus.Clear),
            ],
        };

        When("I open the sheet");
        var response = await _httpClient.PostGameAsync("/api/bingomission/receive", _request, Defaults.PlayerId);

        Then("I expect the four cells received with a potion each, one line, and the first line's 10 potions");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.ShouldContainNoNulls();
        body.GetProperty("updatedMissions").EnumerateArray().Count(mission => mission.GetProperty("status").GetInt32() == 3).Should().Be(4);
        body.GetProperty("rewardMission").GetProperty("items").GetRawText().Should().Be($$"""[{"masterItemId":{{PotionId}},"quantity":4}]""");
        body.GetProperty("reward").GetProperty("items").GetRawText().Should().Be($$"""[{"masterItemId":{{PotionId}},"quantity":14}]""");
        body.GetProperty("updatedBingoMissionSheets").GetRawText().Should().Be($$"""[{"masterBingoMissionSheetId":{{FirstSheetId}},"bingoLineCount":1}]""");
        body.GetProperty("updatedPoints").EnumerateArray().Should().Contain(point =>
            point.GetRawText() == $$"""{"masterPointId":{{MissionPointId}},"quantity":4}""");
        _player.BingoSheets.Should().Equal(new BingoSheetDataModel { MasterBingoMissionSheetId = FirstSheetId, LineCount = 1 });
    }

    [Fact(DisplayName = "Bingo mission receive should pay every line and the completion reward when the sheet fills, and send the next sheet")]
    public async Task Test3()
    {
        Given("every cell of the first sheet cleared");
        _player = _player with
        {
            Missions = [.. Enumerable.Range(0, 9).Select(cell => Record(FirstCellMissionId + cell, 3, MissionStatus.Clear))],
        };

        When("I open the sheet");
        var response = await _httpClient.PostGameAsync("/api/bingomission/receive", _request, Defaults.PlayerId);

        Then("I expect 8 lines, the potions of lines 1 to 8 and the completion character");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("updatedBingoMissionSheets").GetRawText().Should().Be($$"""[{"masterBingoMissionSheetId":{{FirstSheetId}},"bingoLineCount":8}]""");
        body.GetProperty("reward").GetProperty("characters").EnumerateArray().Single()
            .GetProperty("masterCharacterId").GetInt64().Should().Be(RewardCharacterId);
        _player.Items.Single(item => item.MasterId == PotionId).Quantity.Should().Be(9 + (10 + 20 + 30 + 40 + 50 + 60 + 70 + 80));

        Then("I expect the second sheet's cells sent so the game can show them");
        body.GetProperty("updatedMissions").EnumerateArray().Should().Contain(mission =>
            mission.GetRawText() == $$"""{"masterMissionId":{{SecondCellMissionId}},"progress":0,"status":1}""");
    }

    [Fact(DisplayName = "Bingo mission receive should refuse a sheet that does not exist")]
    public async Task Test4()
    {
        When("I open an unknown sheet");
        _request.MasterBingoMissionSheetId = 8003029999;
        var response = await _httpClient.PostGameAsync("/api/bingomission/receive", _request, Defaults.PlayerId);

        Then("I expect a bingo sheet not found error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "BingoSheetNotFound", "This bingo sheet does not exist.", "Bingo sheet 8003029999 does not exist.");
    }

    [Fact(DisplayName = "Bingo mission receive should complete a sheet whose last cell asks for a tower floor, cleared in the season open now")]
    public async Task Test5()
    {
        Given("a cell asking for a floor of the tower season that opens tomorrow, its floor cleared today, and the other eight cells received");
        _masterDataProviderMock.SetUpTowerCellOfNextSeason();
        _player = _player with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = OpenSeasonFloorId, PlayCount = 1, ClearCount = 1, ClearTime = 60 }],
            Missions = [.. Enumerable.Range(1, 8).Select(cell => Record(FirstCellMissionId + cell, 3, MissionStatus.Received))],
            BingoSheets = [new BingoSheetDataModel { MasterBingoMissionSheetId = FirstSheetId, LineCount = 5 }],
        };

        When("I open the sheet");
        var response = await _httpClient.PostGameAsync("/api/bingomission/receive", _request, Defaults.PlayerId);

        Then("I expect the cell received and the sheet complete");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("updatedMissions").EnumerateArray().Should().Contain(mission =>
            mission.GetRawText() == $$"""{"masterMissionId":{{FirstCellMissionId}},"progress":1,"status":3}""");
        body.GetProperty("updatedBingoMissionSheets").GetRawText().Should().Be($$"""[{"masterBingoMissionSheetId":{{FirstSheetId}},"bingoLineCount":8}]""");
    }
}
