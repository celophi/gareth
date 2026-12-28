using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Common;

public static class TestMissionMasterData
{
    public const long MissionPointId = Player.MissionPointId;

    public const long LoginSevenId = 8001010001;
    public const long LoginFourteenId = 8001010002;
    public const long RankFiveId = 8001010101;
    public const long ChapterClearId = 8001011001;
    public const long ClosedMissionId = 8001019999;
    public const long DailyQuestClearId = 8001020001;
    public const long DailyEpisodeClearId = 8001020003;
    public const long TitleMissionId = 8001011002;
    public const long FixedEquipmentMissionId = 8001011003;
    public const long CharacterMissionId = 8001011004;
    public const long StampMissionId = 8001011005;
    public const long RefineMemoryGemMissionId = 8001010301;
    public const long LotteryMissionId = 8001010302;
    public const long TalkAtHomeMissionId = 8001010303;
    public const long SpecialAttackMissionId = 8001013302;
    public const long MaxComboMissionId = 8001013305;
    public const long SkillMissionId = 8001031116;
    public const long CountedMissionId = 8001019001;

    public const long ClearedChapterId = 210010001109;

    public const long FirstSheetId = 8003020001;
    public const long SecondSheetId = 8003020002;
    public const long FirstCellMissionId = 8001050001;
    public const long SecondCellMissionId = 8001050011;

    public const long TowerEpisodeId = 200000040001;
    public const long OpenSeasonFloorId = 210040001110;
    public const long NextSeasonFloorId = 210040001210;

    public const long PotionId = 1010001;
    public const long TitleId = 15001010002;
    public const long StampGroupId = 63002000308;
    public const long FixedEquipmentId = 3014001101;
    public const long FixedMasterEquipmentId = 3001001101;
    public const long RewardCharacterId = 600270019007;

    public const long LoginRewardGroupId = 420021000019;
    public const long PotionRewardGroupId = 420021000020;
    public const long TitleRewardGroupId = 420021000070;
    public const long FixedEquipmentRewardGroupId = 420021000211;
    public const long CharacterRewardGroupId = 420021000101;
    public const long StampRewardGroupId = 420021000102;
    public const long LevelRewardGroupId = 420021001000;

    public static readonly IReadOnlyList<MissionMasterInfo> Missions =
    [
        Mission(LoginSevenId, MissionTypes.LoginCount, 7, rewardGroupId: LoginRewardGroupId),
        Mission(LoginFourteenId, MissionTypes.LoginCount, 14, triggerId: LoginSevenId),
        Mission(RankFiveId, MissionTypes.UserRank, 5),
        Mission(ChapterClearId, MissionTypes.QuestChapterClear, 1, conditionA: $"{ClearedChapterId}"),
        Mission(ClosedMissionId, MissionTypes.QuestClear, 1) with { Release = ReleaseWindow.Never },
        Mission(DailyQuestClearId, MissionTypes.QuestClear, 1, category: MissionMasterInfo.DailyCategory),
        Mission(DailyEpisodeClearId, MissionTypes.QuestEpisodeTypeClear, 1, category: MissionMasterInfo.DailyCategory, conditionA: "2,7"),
        Mission(TitleMissionId, MissionTypes.QuestClear, 1, rewardGroupId: TitleRewardGroupId),
        Mission(FixedEquipmentMissionId, MissionTypes.QuestClear, 1, rewardGroupId: FixedEquipmentRewardGroupId),
        Mission(CharacterMissionId, MissionTypes.QuestClear, 1, rewardGroupId: CharacterRewardGroupId),
        Mission(StampMissionId, MissionTypes.QuestClear, 1, rewardGroupId: StampRewardGroupId),
        Mission(RefineMemoryGemMissionId, MissionTypes.RefineMemoryGem, 3),
        Mission(LotteryMissionId, MissionTypes.LotteryCount, 10),
        Mission(TalkAtHomeMissionId, MissionTypes.TalkAtHome, 3),
        Mission(SpecialAttackMissionId, MissionTypes.BattleSpecialAttack, 10),
        Mission(MaxComboMissionId, MissionTypes.BattleMaxCombo, 100),
        Mission(SkillMissionId, MissionTypes.BattleSkill, 20),
        .. Enumerable.Range(0, 9).Select(cell =>
            Mission(FirstCellMissionId + cell, MissionTypes.QuestClear, 3, category: MissionMasterInfo.BingoCategory, rewardGroupId: PotionRewardGroupId)),
        .. Enumerable.Range(0, 9).Select(cell =>
            Mission(SecondCellMissionId + cell, MissionTypes.QuestClear, 5, category: MissionMasterInfo.BingoCategory)),
    ];

    public static readonly IReadOnlyList<BingoSheetMasterInfo> BingoSheets =
    [
        Sheet(FirstSheetId, 1, FirstCellMissionId),
        Sheet(SecondSheetId, 2, SecondCellMissionId),
    ];

    public static void SetUpMissions(this Mock<IMasterDataProvider> mock)
    {
        mock.SetUpMissionList();
        mock.Setup(a => a.QuestRewardsOf(It.IsAny<long>())).Returns((long groupId) => RewardsOf(groupId));
        mock.Setup(a => a.GetCharacter(It.IsAny<long>())).Returns((long id) => new CharacterMasterInfo(id, 3, 0));
        mock.Setup(a => a.FindFixedEquipment(FixedEquipmentId)).Returns(new FixedEquipmentMasterInfo(
            FixedEquipmentId,
            FixedMasterEquipmentId,
            3,
            12,
            3004010101,
            [new(3006030102, 10620, 2), new(3006030611, 10230, 0)]));
        mock.Setup(a => a.EquipmentLevels).Returns([new(1, 0, false, 0, 0), new(12, 1100, false, 0, 0)]);
    }

    public static void SetUpCountedMission(this Mock<IMasterDataProvider> mock, int missionType, string conditionA = "", string conditionB = "")
    {
        mock.SetUpMissionList();
        IReadOnlyList<MissionMasterInfo> missions =
        [
            .. Missions,
            Mission(CountedMissionId, missionType, 100, conditionA: conditionA) with { ConditionValueB = conditionB },
        ];
        mock.Setup(a => a.Missions).Returns(missions);
        mock.Setup(a => a.FindMission(It.IsAny<long>()))
            .Returns((long id) => missions.FirstOrDefault(mission => mission.MasterMissionId == id));
    }

    public static void SetUpTowerCellOfNextSeason(this Mock<IMasterDataProvider> mock)
    {
        mock.SetUpMissions();
        var nextSeason = new ReleaseWindow(Defaults.UtcNow.UtcDateTime.AddDays(1), null, false);
        IReadOnlyList<MissionMasterInfo> missions =
        [
            .. Missions.Where(mission => mission.MasterMissionId != FirstCellMissionId),
            Mission(FirstCellMissionId, MissionTypes.QuestChapterClear, 1, category: MissionMasterInfo.BingoCategory, conditionA: $"{NextSeasonFloorId}")
                with { Release = nextSeason },
        ];
        mock.Setup(a => a.Missions).Returns(missions);
        mock.Setup(a => a.FindMission(It.IsAny<long>()))
            .Returns((long id) => missions.FirstOrDefault(mission => mission.MasterMissionId == id));
        IReadOnlyList<QuestChapterMasterInfo> floors = [Floor(OpenSeasonFloorId), Floor(NextSeasonFloorId) with { Release = nextSeason }];
        mock.Setup(a => a.QuestChaptersOf(TowerEpisodeId)).Returns(floors);
        mock.Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns((long id) => floors.Single(floor => floor.MasterQuestChapterId == id));
    }

    public static void SetUpLoginCellSinceLaunch(this Mock<IMasterDataProvider> mock)
    {
        mock.SetUpMissions();
        IReadOnlyList<MissionMasterInfo> missions =
        [
            .. Missions.Where(mission => mission.MasterMissionId != FirstCellMissionId),
            Mission(FirstCellMissionId, MissionTypes.LoginCount, 14, category: MissionMasterInfo.BingoCategory),
        ];
        mock.Setup(a => a.Missions).Returns(missions);
        mock.Setup(a => a.FindMission(It.IsAny<long>()))
            .Returns((long id) => missions.FirstOrDefault(mission => mission.MasterMissionId == id));
    }

    public static void SetUpLoginCellOnSecondSheet(this Mock<IMasterDataProvider> mock)
    {
        mock.SetUpMissions();
        IReadOnlyList<MissionMasterInfo> missions =
        [
            .. Missions.Where(mission => mission.MasterMissionId != SecondCellMissionId),
            Mission(SecondCellMissionId, MissionTypes.LoginCount, 14, category: MissionMasterInfo.BingoCategory)
                with { Release = new ReleaseWindow(Defaults.UtcNow.UtcDateTime.AddDays(-1), null, false) },
        ];
        mock.Setup(a => a.Missions).Returns(missions);
        mock.Setup(a => a.FindMission(It.IsAny<long>()))
            .Returns((long id) => missions.FirstOrDefault(mission => mission.MasterMissionId == id));
    }

    public static async Task ShouldReportCountedMissionAsync(this HttpResponseMessage response, int progress)
    {
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("missions").EnumerateArray().Select(mission => mission.GetRawText()).Should().Contain(
            $$"""{"masterMissionId":{{CountedMissionId}},"progress":{{progress}},"status":1}""");
    }

    public static void SetUpMissionList(this Mock<IMasterDataProvider> mock)
    {
        mock.Setup(a => a.Missions).Returns(Missions);
        mock.Setup(a => a.FindMission(It.IsAny<long>()))
            .Returns((long id) => Missions.FirstOrDefault(mission => mission.MasterMissionId == id));
        mock.Setup(a => a.BingoSheets).Returns(BingoSheets);
        mock.Setup(a => a.MissionAchievements).Returns(
        [
            new(1, 1, 0, LevelRewardGroupId),
            new(2, 301, 10, LevelRewardGroupId),
        ]);
    }

    internal static MissionDataModel Record(long masterMissionId, long count, MissionStatus status) =>
        new() { MasterMissionId = masterMissionId, Count = count, Status = (int)status };

    internal static BalanceDataModel Balance(long masterId, int quantity) => new() { MasterId = masterId, Quantity = quantity };

    private static IReadOnlyList<QuestRewardMasterInfo> RewardsOf(long groupId) => groupId switch
    {
        LoginRewardGroupId => [new(1, groupId, RewardType.Gem, 0, 50)],
        PotionRewardGroupId => [new(2, groupId, RewardType.Item, PotionId, 1)],
        TitleRewardGroupId => [new(3, groupId, RewardType.Title, TitleId, 1)],
        FixedEquipmentRewardGroupId => [new(4, groupId, RewardType.FixedEquipment, FixedEquipmentId, 1)],
        CharacterRewardGroupId => [new(5, groupId, RewardType.Character, RewardCharacterId, 1)],
        StampRewardGroupId => [new(8, groupId, RewardType.Stamp, StampGroupId, 1)],
        LevelRewardGroupId => [new(6, groupId, RewardType.Gem, 0, 100)],
        >= 420021100001 and <= 420021100008 => [new(7, groupId, RewardType.Item, PotionId, (int)(groupId - 420021100000) * 10)],
        _ => [],
    };

    private static MissionMasterInfo Mission(
        long id,
        int type,
        int goal,
        int category = MissionMasterInfo.NormalCategory,
        long triggerId = 0,
        string conditionA = "",
        long rewardGroupId = 0) =>
        new(id, category, type, triggerId, goal, conditionA, string.Empty, rewardGroupId, 1, ReleaseWindow.Always);

    private static QuestChapterMasterInfo Floor(long id) => new(id, TowerEpisodeId, 0, 0, 0, 0, 0, 0, 0, 0) { ChapterNum = 10 };

    private static BingoSheetMasterInfo Sheet(long id, int index, long firstMissionId) =>
        new(
            id,
            2000,
            index,
            [.. Enumerable.Range(1, 8).Select(line => 420021100000L + line)],
            CharacterRewardGroupId,
            [.. Enumerable.Range(0, 9).Select(cell => new BingoCellMasterInfo(cell + 1, firstMissionId + cell))],
            ReleaseWindow.Always);
}
