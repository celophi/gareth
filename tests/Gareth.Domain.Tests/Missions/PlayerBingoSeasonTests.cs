using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Missions;

public class PlayerBingoSeasonTests
{
    private const long MissionId = 8001050055;
    private const long TowerEpisodeId = 200000040001;
    private const long FirstSeasonFloorId = 210040001110;
    private const long FirstSeasonHardFloorId = 210040009110;
    private const long FirstSeasonNextFloorId = 210040001112;
    private const long SecondSeasonFloorId = 210040001210;

    private static readonly DateTime SecondSeasonAt = new(2022, 12, 20, 2, 0, 0);
    private static readonly DateTimeOffset InFirstSeason = new(SecondSeasonAt.AddSeconds(-1), TimeSpan.Zero);
    private static readonly DateTimeOffset InSecondSeason = new(SecondSeasonAt, TimeSpan.Zero);
    private static readonly ReleaseWindow FirstSeason = new(new DateTime(2022, 4, 1, 6, 0, 0), SecondSeasonAt.AddSeconds(-1), false);
    private static readonly ReleaseWindow SecondSeason = new(SecondSeasonAt, null, false);

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    private int _category = MissionMasterInfo.BingoCategory;

    public PlayerBingoSeasonTests()
    {
        QuestChapterMasterInfo[] floors =
        [
            Floor(FirstSeasonFloorId, 10, FirstSeason),
            Floor(FirstSeasonHardFloorId, 10, FirstSeason) with { Difficulty = 2 },
            Floor(FirstSeasonNextFloorId, 12, FirstSeason),
            Floor(SecondSeasonFloorId, 10, SecondSeason),
        ];
        _masterDataProviderMock
            .Setup(a => a.Missions)
            .Returns(() => [new(MissionId, _category, MissionTypes.QuestChapterClear, 0, 1, $"{SecondSeasonFloorId}", "", 0, 1, SecondSeason)]);
        _masterDataProviderMock
            .Setup(a => a.BingoSheets)
            .Returns([new(8003020006, 2000, 6, [], 0, [new BingoCellMasterInfo(5, MissionId)], ReleaseWindow.Always)]);
        _masterDataProviderMock.Setup(a => a.QuestChaptersOf(TowerEpisodeId)).Returns(floors);
        _masterDataProviderMock.Setup(a => a.GetQuestChapter(SecondSeasonFloorId)).Returns(floors[^1]);
    }

    [Theory(DisplayName = "Bingo cell should count the floor it asks for, or the same floor of the season open now, when ")]
    [InlineData("the first season is open and its floor was cleared", false, FirstSeasonFloorId, MissionStatus.Clear)]
    [InlineData("the first season is open and nothing was cleared", false, 0, MissionStatus.Progress)]
    [InlineData("the first season is open and another floor was cleared", false, FirstSeasonNextFloorId, MissionStatus.Progress)]
    [InlineData("the first season is open and the floor was cleared at another difficulty", false, FirstSeasonHardFloorId, MissionStatus.Progress)]
    [InlineData("the second season is open and its floor was cleared", true, SecondSeasonFloorId, MissionStatus.Clear)]
    [InlineData("the second season is open and only the first season's floor was cleared", true, FirstSeasonFloorId, MissionStatus.Progress)]
    public void Test1(string _, bool isSecondSeason, long clearedChapterId, MissionStatus expected)
    {
        Given("a cell asking for floor 10 of the second season");
        var player = WithCleared(clearedChapterId);

        When("the player gets their missions");
        var missions = player.RefreshMissions(_masterDataProviderMock.Object, isSecondSeason ? InSecondSeason : InFirstSeason);

        Then("I expect the cell sent, cleared only by a floor that counts");
        missions.Should().Equal(new MissionProgress(MissionId, expected == MissionStatus.Clear ? 1 : 0, expected));
    }

    [Fact(DisplayName = "Bingo cell should stay cleared when the next season opens")]
    public void Test2()
    {
        Given("a cell cleared with the first season's floor");
        var player = WithCleared(FirstSeasonFloorId);
        player.RefreshMissions(_masterDataProviderMock.Object, InFirstSeason);

        When("the player gets their missions in the second season");
        var missions = player.RefreshMissions(_masterDataProviderMock.Object, InSecondSeason);

        Then("I expect the cell still cleared");
        missions.Should().Equal(new MissionProgress(MissionId, 1, MissionStatus.Clear));
    }

    [Fact(DisplayName = "Mission outside bingo should stay closed until its own season opens")]
    public void Test3()
    {
        Given("a special mission asking for floor 10 of the second season, and the first season's floor cleared");
        _category = MissionMasterInfo.EventCategory;
        var player = WithCleared(FirstSeasonFloorId);

        When("the player gets their missions in the first season");
        var missions = player.RefreshMissions(_masterDataProviderMock.Object, InFirstSeason);

        Then("I expect no mission, since each season has special missions of its own");
        missions.Should().BeEmpty();
    }

    private static QuestChapterMasterInfo Floor(long id, int number, ReleaseWindow release) =>
        new(id, TowerEpisodeId, 0, 0, 0, 0, 0, 0, 0, 0) { ChapterNum = number, Difficulty = 1, Release = release };

    private static Player WithCleared(long chapterId) =>
        TestPlayers.With(parts => parts with { QuestLog = new QuestLog([new QuestChapterRecord(chapterId, 1, 1, 30)], null, null) });
}
