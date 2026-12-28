using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Quests;

public sealed class QuestLog(IEnumerable<QuestChapterRecord> chapters, QuestBattle? battle, PaidQuestDrops? lastPaidDrops)
{
    public const int MostDefeatsPaid = 99;

    private readonly Dictionary<long, QuestChapterRecord> _chapters = chapters.ToDictionary(chapter => chapter.MasterQuestChapterId);

    public static QuestLog Empty => new([], null, null);

    public IReadOnlyCollection<QuestChapterRecord> Chapters => _chapters.Values;

    public QuestBattle? Battle { get; private set; } = battle;

    public PaidQuestDrops? LastPaidDrops { get; private set; } = lastPaidDrops;

    internal QuestChapterRecord ChapterAt(long masterQuestChapterId) =>
        _chapters.GetValueOrDefault(masterQuestChapterId, QuestChapterRecord.Unplayed(masterQuestChapterId));

    internal QuestBattle BeginBattle(
        QuestStart start,
        int partyId,
        bool isResumable,
        int dropTrialsRatio,
        IMasterDataProvider masterDataProvider,
        IRandomProvider randomProvider)
    {
        Battle = new QuestBattle(
            start.MasterQuestChapterId,
            [
                .. start.Enemies
                    .Where(enemy => enemy.MasterQuestDropGroupId != 0)
                    .DistinctBy(enemy => enemy.EnemyId)
                    .Select(enemy => new QuestEnemyDrops(
                        enemy.EnemyId,
                        [
                            .. QuestDropRoll.Roll(masterDataProvider.QuestDropsOf(enemy.MasterQuestDropGroupId), dropTrialsRatio, randomProvider)
                                .Where(drop => IsKept(drop.MasterRewardGroupId, masterDataProvider))
                                .Select(drop => drop.MasterQuestDropId),
                        ]))
                    .Where(enemy => enemy.MasterQuestDropIds.Count > 0),
            ])
        {
            PartyId = partyId,
            BoostItemIds = start.BoostItemIds,
            Roster = isResumable ? start.Enemies : [],
            Helpers = start.Helpers,
            CoopRoomId = start.CoopRoomId,
        };

        return Battle;
    }

    internal QuestBattle Continue(QuestChapterMasterInfo masterInfo)
    {
        if (Battle is not { } battle || battle.MasterQuestChapterId != masterInfo.MasterQuestChapterId)
        {
            throw new GameException(GameErrorType.QuestNotInProgress, "There is no battle in progress to continue.");
        }

        if (!masterInfo.CanContinue || battle.ContinueCount >= masterInfo.MaxContinueCount)
        {
            throw new GameException(
                GameErrorType.QuestContinueUnavailable,
                $"Chapter {masterInfo.MasterQuestChapterId} allows {(masterInfo.CanContinue ? masterInfo.MaxContinueCount : 0)} continues; {battle.ContinueCount} were used.");
        }

        Battle = battle with { ContinueCount = battle.ContinueCount + 1 };

        return Battle;
    }

    internal void AbandonBattle() => Battle = null;

    internal QuestSettlement Settle(QuestPlay play, QuestChapterMasterInfo masterInfo, IMasterDataProvider masterDataProvider)
    {
        var continues = ContinuesUsedIn(play.MasterQuestChapterId);
        var before = ChapterAt(play.MasterQuestChapterId);
        var (drops, shownDropIds) = SettleDrops(play, masterDataProvider);
        RecordPlay(play.MasterQuestChapterId, play.IsCleared, play.ClearTime);
        var newTreasureChests = OpenTreasureChests(play, masterDataProvider);
        var newMissions = AchieveMissions(play, continues, masterInfo, masterDataProvider);

        return new QuestSettlement(
            before, ChapterAt(play.MasterQuestChapterId), drops, shownDropIds, newTreasureChests, newMissions, play.IsCleared);
    }

    private int ContinuesUsedIn(long masterQuestChapterId) =>
        Battle is { } battle && battle.MasterQuestChapterId == masterQuestChapterId ? battle.ContinueCount : 0;

    private (List<QuestDropMasterInfo> Paid, IReadOnlyList<long> Shown) SettleDrops(QuestPlay play, IMasterDataProvider masterDataProvider)
    {
        if (Battle is not { } battle)
        {
            return ([], LastPaidDrops is { } last && last.MasterQuestChapterId == play.MasterQuestChapterId
                ? last.MasterQuestDropIds
                : []);
        }

        Battle = null;
        var paid = play.IsCleared && battle.MasterQuestChapterId == play.MasterQuestChapterId
            ? DropsOf(battle, play.DefeatedEnemies, masterDataProvider)
            : [];
        LastPaidDrops = new PaidQuestDrops(play.MasterQuestChapterId, [.. paid.Select(drop => drop.MasterQuestDropId)]);

        return (paid, LastPaidDrops.MasterQuestDropIds);
    }

    private void RecordPlay(long masterQuestChapterId, bool cleared, int clearTime) =>
        _chapters[masterQuestChapterId] = ChapterAt(masterQuestChapterId).Played(cleared, clearTime);

    private List<TreasureChestMasterInfo> OpenTreasureChests(QuestPlay play, IMasterDataProvider masterDataProvider)
    {
        if (!play.IsCleared || play.OpenedTreasureChestIds.Count == 0)
        {
            return [];
        }

        var record = ChapterAt(play.MasterQuestChapterId);
        var newIds = play.OpenedTreasureChestIds.Except(record.MasterTreasureChestIds).ToHashSet();
        List<TreasureChestMasterInfo> opened =
        [
            .. masterDataProvider.TreasureChestsOf(play.MasterQuestChapterId)
                .Where(chest => newIds.Contains(chest.MasterTreasureChestId))
                .Where(chest => IsKept(chest.MasterRewardGroupId, masterDataProvider)),
        ];
        _chapters[play.MasterQuestChapterId] = record with
        {
            MasterTreasureChestIds = [.. record.MasterTreasureChestIds.Union(opened.Select(chest => chest.MasterTreasureChestId))],
        };

        return opened;
    }

    private List<QuestMissionMasterInfo> AchieveMissions(
        QuestPlay play, int continues, QuestChapterMasterInfo masterInfo, IMasterDataProvider masterDataProvider)
    {
        var missions = masterDataProvider.QuestMissionsOf(masterInfo.MasterQuestMissionGroupId);
        if (!play.IsCleared || missions.Count == 0)
        {
            return [];
        }

        var record = ChapterAt(play.MasterQuestChapterId);
        var rank = masterDataProvider.FindQuestTimeRank(masterInfo.MasterQuestTimeRankId)?.RankOf(play.ClearTime) ?? 0;
        var achieved = record.ClearedMasterQuestMissionIds
            .Union(missions.Where(mission => IsAchieved(mission, play, continues, rank)).Select(mission => mission.MasterQuestMissionId))
            .ToHashSet();
        var tasks = missions.Where(mission => mission.MissionType != (int)QuestMissionType.Complete).ToList();
        if (tasks.Count > 0 && tasks.All(mission => achieved.Contains(mission.MasterQuestMissionId)))
        {
            achieved.UnionWith(missions
                .Where(mission => mission.MissionType == (int)QuestMissionType.Complete)
                .Select(mission => mission.MasterQuestMissionId));
        }

        var newMissions = missions
            .Where(mission => achieved.Contains(mission.MasterQuestMissionId))
            .Where(mission => !record.ClearedMasterQuestMissionIds.Contains(mission.MasterQuestMissionId))
            .ToList();
        _chapters[play.MasterQuestChapterId] = record with
        {
            ClearedMasterQuestMissionIds =
                [.. record.ClearedMasterQuestMissionIds.Concat(newMissions.Select(mission => mission.MasterQuestMissionId))],
        };

        return newMissions;
    }

    private static bool IsKept(long masterRewardGroupId, IMasterDataProvider masterDataProvider) =>
        masterDataProvider.QuestRewardsOf(masterRewardGroupId) is { Count: > 0 } rewards && rewards.All(reward => reward.IsKept);

    private static List<QuestDropMasterInfo> DropsOf(
        QuestBattle battle, IReadOnlyList<QuestEnemyDefeat> defeatedEnemies, IMasterDataProvider masterDataProvider) =>
    [
        .. defeatedEnemies
            .DistinctBy(enemy => enemy.EnemyId)
            .SelectMany(enemy => Enumerable
                .Repeat(battle.DropsOf(enemy.EnemyId), Math.Clamp(enemy.DefeatCount, 0, MostDefeatsPaid))
                .SelectMany(dropIds => dropIds))
            .Select(masterDataProvider.FindQuestDrop)
            .OfType<QuestDropMasterInfo>(),
    ];

    private static bool IsAchieved(QuestMissionMasterInfo mission, QuestPlay play, int continues, int rank) =>
        (QuestMissionType)mission.MissionType switch
        {
            QuestMissionType.ClearRank => rank >= mission.RequiredValue,
            QuestMissionType.NotContinue => continues == 0,
            QuestMissionType.DeadCharacter => play.KnockOuts <= mission.RequiredValue,
            QuestMissionType.MaxCombo => play.MaxCombo >= mission.RequiredValue,
            QuestMissionType.SpecialAttackCount => play.SpecialAttackCount >= mission.RequiredValue,
            QuestMissionType.ElementAttackCount => play.ElementAttackCount >= mission.RequiredValue,
            QuestMissionType.DontUseItem => play.UsedItems.All(item => item.Quantity <= 0),
            _ => false,
        };
}
