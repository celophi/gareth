using Gareth.Domain.Equipments;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Missions;

public class PlayerQuestRankMissionTests
{
    private const long ChapterId = 210030001118;
    private const long OtherChapterId = 210030001119;
    private const long TimeRankId = 280002000001;
    private const long MissionId = 8001031005;

    private readonly Mock<IMasterDataProvider> _masterMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private readonly Mock<IEquipmentLotteryService> _equipmentLotteryMock = new();

    public PlayerQuestRankMissionTests()
    {
        _masterMock.Setup(a => a.GetQuestChapter(It.IsAny<long>())).Returns((long id) =>
            new QuestChapterMasterInfo(id, 200000030001, 1, 0, 0, 0, 0, 0, 0, TimeRankId));
        _masterMock.Setup(a => a.FindQuestTimeRank(TimeRankId))
            .Returns(new QuestTimeRankMasterInfo(TimeRankId, 40, 60, 80));
        _masterMock.Setup(a => a.UserLevelExp).Returns([0, 100]);
    }

    [Fact(DisplayName = "Player should count a repeated S-rank clear of the target chapter")]
    public void Test1()
    {
        Given("a mission asking for three S-rank clears of one chapter");
        var mission = Mission(3);
        UseMission(mission);
        var player = TestPlayers.With();
        Finish(player, ChapterId, 40);

        When("the player clears the same chapter at S rank again");
        var second = Finish(player, ChapterId, 40);

        Then("the rank mission progresses to two and remains below its goal");
        second.Should().Contain(new MissionProgress(MissionId, 2, MissionStatus.Progress));
        player.MissionRecords.Single(record => record.MasterMissionId == MissionId)
            .Should().Be(new MissionRecord(MissionId, 2, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Player should clear a repeatable S-rank mission when the goal is reached")]
    public void Test5()
    {
        Given("a mission asking for three S-rank clears, with two already counted");
        UseMission(Mission(3));
        var player = TestPlayers.With(parts => parts with
        {
            QuestLog = new QuestLog([new QuestChapterRecord(ChapterId, 2, 2, 40)], null, null),
            MissionLog = new MissionLog([new MissionRecord(MissionId, 2, MissionStatus.Progress)], [], null),
        });

        When("the player clears the chapter at S rank again");
        var result = Finish(player, ChapterId, 40);

        Then("the mission is cleared at three");
        result.Should().Contain(new MissionProgress(MissionId, 3, MissionStatus.Clear));
        player.MissionRecords.Single(record => record.MasterMissionId == MissionId)
            .Should().Be(new MissionRecord(MissionId, 3, MissionStatus.Clear));
    }

    [Theory(DisplayName = "Player should not advance a chapter S-rank mission for ")]
    [InlineData("an A-rank clear of the target chapter", ChapterId, 41)]
    [InlineData("an S-rank clear of another chapter", OtherChapterId, 40)]
    public void Test4(string _, long chapterId, int clearTime)
    {
        Given("a mission with one S-rank clear of its target chapter");
        UseMission(Mission(3));
        var player = TestPlayers.With();
        Finish(player, ChapterId, 40);

        When("the player clears this chapter at this rank");
        var result = Finish(player, chapterId, clearTime);

        Then("the mission remains at one");
        result.Should().NotContain(progress => progress.MasterMissionId == MissionId);
        player.MissionRecords.Single(record => record.MasterMissionId == MissionId).Count.Should().Be(1);
    }

    [Fact(DisplayName = "Player should retain a prior S-rank clear when a repeat-count mission first becomes available")]
    public void Test2()
    {
        Given("a previously S-ranked chapter and a new mission asking for five S-rank clears");
        var mission = Mission(5);
        UseMission(mission);
        var player = TestPlayers.With(parts => parts with
        {
            QuestLog = new QuestLog([new QuestChapterRecord(ChapterId, 1, 1, 40)], null, null),
        });

        player.RefreshMissions(_masterMock.Object, Defaults.UtcNow);

        When("the player repeats the S-rank clear");
        var repeated = Finish(player, ChapterId, 40);

        Then("the older clear counts once and the new clear raises progress to two");
        repeated.Should().Contain(new MissionProgress(MissionId, 2, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Player should not reopen a received one-clear rank mission after another S-rank clear")]
    public void Test3()
    {
        Given("a received one-clear rank mission");
        var mission = Mission(1);
        UseMission(mission);
        var player = TestPlayers.With(parts => parts with
        {
            MissionLog = new MissionLog([new MissionRecord(MissionId, 1, MissionStatus.Received)], [], null),
        });

        When("the player clears the chapter at S rank again");
        Finish(player, ChapterId, 40);

        Then("the mission remains received once");
        player.MissionRecords.Single(record => record.MasterMissionId == MissionId)
            .Should().Be(new MissionRecord(MissionId, 1, MissionStatus.Received));
    }

    private void UseMission(MissionMasterInfo mission)
    {
        _masterMock.Setup(a => a.Missions).Returns([mission]);
        _masterMock.Setup(a => a.FindMission(mission.MasterMissionId)).Returns(mission);
    }

    private IReadOnlyList<MissionProgress> Finish(Gareth.Domain.Players.Player player, long chapterId, int clearTime)
    {
        player.FinishQuest(new QuestPlay(chapterId, true, clearTime, [], [], []),
            _masterMock.Object, _equipmentLotteryMock.Object, Defaults.UtcNow);
        return player.SettleMissions(_masterMock.Object, Defaults.UtcNow);
    }

    private static MissionMasterInfo Mission(int goal) => new(
        MissionId, MissionMasterInfo.EventCategory, MissionTypes.QuestChapterClearTimeRank,
        0, goal, ChapterId.ToString(System.Globalization.CultureInfo.InvariantCulture),
        QuestTimeRankMasterInfo.RankS.ToString(System.Globalization.CultureInfo.InvariantCulture),
        0, 0, ReleaseWindow.Always);
}
