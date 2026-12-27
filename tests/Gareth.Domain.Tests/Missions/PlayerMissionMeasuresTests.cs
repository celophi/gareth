using System.Globalization;
using Gareth.Domain.Equipments;
using Gareth.Domain.Gifts;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Quests;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Missions;

public class PlayerMissionMeasuresTests
{
    private const long MissionId = 8001010501;
    private const long HollySeriesId = 3002000025;
    private const long OtherSeriesId = 3002000003;
    private const long RankingEventId = 320000001001;
    private const long EventPointId = 401020049;
    private const long StampGroupId = 63002000308;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    private MissionMasterInfo _mission = Mission(MissionTypes.EquipmentSeries, 3);

    public PlayerMissionMeasuresTests()
    {
        _masterDataProviderMock.Setup(a => a.Missions).Returns(() => [_mission]);
        _masterDataProviderMock
            .Setup(a => a.FindMission(It.IsAny<long>()))
            .Returns((long id) => id == _mission.MasterMissionId ? _mission : null);
        _masterDataProviderMock
            .Setup(a => a.FindEquipment(It.IsAny<long>()))
            .Returns((long id) => new EquipmentMasterInfo(id, (int)(id % 10)) { MasterEquipmentSeriesId = id / 10 % 10 == 1 ? HollySeriesId : OtherSeriesId });
    }

    [Fact(DisplayName = "Player should measure the armor set mission by the allies wearing three armor pieces of one series")]
    public void Test1()
    {
        Given("one ally in a full Holly armor set, one in a full other armor set, and one with a mixed set");
        var player = WithGear(
            Worn("c1", 11, 12, 13),
            Worn("c2", 21, 22, 23),
            Worn("c3", 11, 22, 13));

        When("I refresh the missions");
        var missions = player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect two allies counted");
        missions.Should().Equal(new MissionProgress(MissionId, 2, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Player should measure the accessory set mission by the allies wearing three accessories of one series")]
    public void Test2()
    {
        Given("an accessory set mission, one ally with a full accessory set and one with only armor");
        _mission = Mission(MissionTypes.EquipmentAccessorySeries, 3);
        var player = WithGear(
            Worn("c1", 14, 15, 16),
            Worn("c2", 11, 12, 13));

        When("I refresh the missions");
        var missions = player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect one ally counted");
        missions.Should().Equal(new MissionProgress(MissionId, 1, MissionStatus.Progress));
    }

    [Theory(DisplayName = "Player should clear the set effect mission for a series when an ally wears ")]
    [InlineData("its armor set", 11, 12, 13, 1)]
    [InlineData("its accessory set", 14, 15, 16, 1)]
    [InlineData("another series' set", 21, 22, 23, 0)]
    public void Test3(string _, long head, long body, long arm, int expected)
    {
        Given("a mission for the Holly set effect");
        _mission = Mission(MissionTypes.EquipmentSeriesEfficacy, 1, HollySeriesId.ToString(CultureInfo.InvariantCulture));
        var player = WithGear(Worn("c1", head, body, arm));

        When("I refresh the missions");
        var missions = player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect it cleared only for a Holly set");
        missions.Should().Equal(new MissionProgress(MissionId, expected, expected == 1 ? MissionStatus.Clear : MissionStatus.Progress));
    }

    [Theory(DisplayName = "Player should clear the ranked event score mission when the best score ")]
    [InlineData("reaches the score asked for", 100_000, 1)]
    [InlineData("falls short of it", 100_001, 0)]
    public void Test4(string _, int asked, int expected)
    {
        Given("a best score of 100,000 in the ranked event and a mission asking for a score in it");
        _mission = Mission(MissionTypes.RankingHighScore, 1, RankingEventId.ToString(CultureInfo.InvariantCulture), asked.ToString(CultureInfo.InvariantCulture));
        var run = new RankingRun(200000032001, 200000032001001, RankingScore.None with { TotalScore = 100_000 }, 60, [], Defaults.UtcNow);
        var player = TestPlayers.With(parts => parts with { RankingLog = new RankingLog([new RankingRecord(RankingEventId, run, [], null, false)]) });

        When("I refresh the missions");
        var missions = player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect it cleared only when the score was reached");
        missions.Should().Equal(new MissionProgress(MissionId, expected, expected == 1 ? MissionStatus.Clear : MissionStatus.Progress));
    }

    [Fact(DisplayName = "Player should count the event points it receives toward the mission for that point")]
    public void Test5()
    {
        Given("a mission for 1,000 of the event's points, and two gifts of 400 of them");
        _mission = Mission(MissionTypes.PointAddTotalQuantity, 1000, EventPointId.ToString(CultureInfo.InvariantCulture));
        var player = WithGifts(Gift("g1", RewardType.Point, EventPointId, 400), Gift("g2", RewardType.Point, EventPointId, 400));
        player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        When("the player receives both gifts");
        player.ReceiveGifts(["g1", "g2"], _masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect 800 counted when the missions are settled");
        var missions = player.SettleMissions(_masterDataProviderMock.Object, Defaults.UtcNow);
        missions.Should().Equal(new MissionProgress(MissionId, 800, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Player should keep a stamp group it is given once, after the preset group every player has")]
    public void Test6()
    {
        Given("a player who already received a gift of a stamp group, and a second gift of the same group");
        var player = WithGifts(Gift("g1", RewardType.Stamp, StampGroupId, 1), Gift("g2", RewardType.Stamp, StampGroupId, 1));
        player.ReceiveGifts(["g1"], _masterDataProviderMock.Object, Defaults.UtcNow);

        When("the player receives the second gift");
        var second = player.ReceiveGifts(["g2"], _masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the group reported again but kept once, after the preset group");
        second.Rewards.StampGroupIds.Should().Equal(StampGroupId);
        player.StampGroupIds.Should().Equal(Player.PresetStampGroupId, StampGroupId);
    }

    [Theory(DisplayName = "Player should measure a chapter clear mission when ")]
    [InlineData("Tower 1 was cleared", MissionTypes.QuestChapterClear, 210040001102, 1)]
    [InlineData("Tower 2 was cleared", MissionTypes.QuestChapterClear, 210040001202, 1)]
    [InlineData("another chapter was cleared", MissionTypes.QuestChapterClear, 999, 0)]
    [InlineData("Tower 1 was cleared in single play", MissionTypes.QuestChapterClearSinglePlay, 210040001102, 1)]
    [InlineData("Tower 2 was cleared in single play", MissionTypes.QuestChapterClearSinglePlay, 210040001202, 1)]
    [InlineData("another chapter was cleared in single play", MissionTypes.QuestChapterClearSinglePlay, 999, 0)]
    public void Test7(string _, int missionType, long clearedChapterId, int expected)
    {
        Given("a chapter clear mission accepting corresponding floors from two tower seasons");
        _mission = Mission(missionType, 1, "210040001102,210040001202");
        var player = TestPlayers.With(parts => parts with
        {
            QuestLog = new QuestLog([new QuestChapterRecord(clearedChapterId, 1, 1, 30)], null, null),
        });

        When("I refresh the missions");
        var missions = player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the mission cleared for either listed floor, but not an unrelated one");
        missions.Should().Equal(new MissionProgress(MissionId, expected, expected == 1 ? MissionStatus.Clear : MissionStatus.Progress));
    }

    private static MissionMasterInfo Mission(int type, int goal, string conditionA = "", string conditionB = "") =>
        new(MissionId, MissionMasterInfo.NormalCategory, type, 0, goal, conditionA, conditionB, 0, 1, ReleaseWindow.Always);

    private static Player WithGifts(params GiftRecord[] gifts) =>
        TestPlayers.With(parts => parts with { GiftBox = new GiftBox(gifts, PossessionExtensions.None, gifts.Length) });

    private static GiftRecord Gift(string giftId, RewardType rewardType, long itemId, int count) =>
        new(giftId, rewardType, itemId, count, 0, Defaults.RegisteredAt);

    private static Player WithGear(params IEnumerable<EquipmentRecord>[] worn) =>
        TestPlayers.With(parts => parts with { Armory = new Armory(worn.SelectMany(pieces => pieces), 0) });

    private static IEnumerable<EquipmentRecord> Worn(string characterId, params long[] masterEquipmentIds) =>
        masterEquipmentIds.Select(masterEquipmentId => new EquipmentRecord(
            $"{characterId}-{masterEquipmentId}", masterEquipmentId, 3, 1, 0, 0, [], characterId, false, Defaults.RegisteredAt));
}
