using Gareth.Domain.Equipments;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int MostDefeatsPaid = 99;

    public QuestChapterRecord QuestChapterAt(long masterQuestChapterId) =>
        _questChapters.GetValueOrDefault(masterQuestChapterId, QuestChapterRecord.Unplayed(masterQuestChapterId));

    public QuestBattle StartQuest(
        long masterQuestChapterId,
        IReadOnlyList<QuestEnemy> enemies,
        IMasterDataProvider masterDataProvider,
        IRandomProvider randomProvider,
        bool isRetry,
        bool chargesStamina,
        DateTimeOffset now)
    {
        if (chargesStamina && !isRetry)
        {
            ChargeStamina(masterDataProvider.GetQuestChapter(masterQuestChapterId), masterDataProvider, now);
        }

        QuestBattle = new QuestBattle(
            masterQuestChapterId,
            [
                .. enemies
                    .Where(enemy => enemy.MasterQuestDropGroupId != 0)
                    .DistinctBy(enemy => enemy.EnemyId)
                    .Select(enemy => new QuestEnemyDrops(
                        enemy.EnemyId,
                        [
                            .. QuestDropRoll.Roll(masterDataProvider.QuestDropsOf(enemy.MasterQuestDropGroupId), randomProvider)
                                .Where(drop => IsKept(drop.MasterRewardGroupId, masterDataProvider))
                                .Select(drop => drop.MasterQuestDropId),
                        ]))
                    .Where(enemy => enemy.MasterQuestDropIds.Count > 0),
            ]);

        return QuestBattle;
    }

    public QuestFinishOutcome FinishQuest(
        QuestPlay play, IMasterDataProvider masterDataProvider, IEquipmentLotteryService equipmentLotteryService, DateTimeOffset now)
    {
        var (drops, shownDropIds) = SettleQuestDrops(play, masterDataProvider);
        RecordQuestPlay(play.MasterQuestChapterId, play.IsCleared, play.ClearTime);
        var newTreasureChests = NewTreasureChestsOf(play, masterDataProvider);
        RecordOpenedTreasureChests(play.MasterQuestChapterId, newTreasureChests.Select(chest => chest.MasterTreasureChestId));
        var masterInfo = masterDataProvider.GetQuestChapter(play.MasterQuestChapterId);
        var newMissions = AchieveQuestMissions(play, masterInfo, masterDataProvider);
        var record = QuestChapterAt(play.MasterQuestChapterId);
        var isFirstCleared = play.IsCleared && record.ClearCount == 1;
        var clearRewards = play.IsCleared ? masterDataProvider.QuestRewardsOf(masterInfo.ClearMasterRewardGroupId) : [];
        var firstClearRewards = isFirstCleared ? masterDataProvider.QuestRewardsOf(masterInfo.FirstClearMasterRewardGroupId) : [];
        var treasureChestRewards = newTreasureChests.SelectMany(chest => masterDataProvider.QuestRewardsOf(chest.MasterRewardGroupId));
        var dropRewards = drops.SelectMany(drop => masterDataProvider.QuestRewardsOf(drop.MasterRewardGroupId));
        var missionRewards = newMissions.SelectMany(mission => masterDataProvider.QuestRewardsOf(mission.MasterRewardGroupId));
        var lucre = play.IsCleared ? masterInfo.RewardGold : 0;
        var unitExp = play.IsCleared && !play.IsIgnoreExp ? masterInfo.RewardUnitExp : 0;
        var grownCharacters = unitExp > 0 ? GrowParty(unitExp, masterDataProvider) : [];
        var userExp = play.IsCleared ? masterInfo.RewardUserExp : 0;
        GainRankExp(userExp, masterDataProvider, now);
        var usedItems = Items.Use(play.UsedItems);
        var tutorialItems = ReceiveTutorialGifts();
        var granted = Grant(
            [.. clearRewards, .. firstClearRewards, .. treasureChestRewards, .. dropRewards, .. missionRewards],
            lucre,
            equipmentLotteryService,
            now);

        return new QuestFinishOutcome(
            this,
            record.ToView(masterInfo),
            isFirstCleared,
            userExp,
            unitExp,
            lucre,
            clearRewards,
            granted with { Items = [.. granted.Items.Concat(tutorialItems).UnionBy(usedItems, item => item.MasterId)] },
            shownDropIds,
            grownCharacters,
            [.. newMissions.Select(mission => mission.MasterQuestMissionId)]);
    }

    private static bool IsKept(long masterRewardGroupId, IMasterDataProvider masterDataProvider) =>
        masterDataProvider.QuestRewardsOf(masterRewardGroupId) is { Count: > 0 } rewards && rewards.All(reward => reward.IsKept);

    private (List<QuestDropMasterInfo> Paid, IReadOnlyList<long> Shown) SettleQuestDrops(
        QuestPlay play, IMasterDataProvider masterDataProvider)
    {
        if (QuestBattle is not { } battle)
        {
            return ([], LastPaidQuestDrops is { } last && last.MasterQuestChapterId == play.MasterQuestChapterId
                ? last.MasterQuestDropIds
                : []);
        }

        QuestBattle = null;
        var paid = play.IsCleared && battle.MasterQuestChapterId == play.MasterQuestChapterId
            ? DropsOf(battle, play.DefeatedEnemies, masterDataProvider)
            : [];
        LastPaidQuestDrops = new PaidQuestDrops(play.MasterQuestChapterId, [.. paid.Select(drop => drop.MasterQuestDropId)]);

        return (paid, LastPaidQuestDrops.MasterQuestDropIds);
    }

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

    private void RecordQuestPlay(long masterQuestChapterId, bool cleared, int clearTime) =>
        _questChapters[masterQuestChapterId] = QuestChapterAt(masterQuestChapterId).Played(cleared, clearTime);

    private void RecordOpenedTreasureChests(long masterQuestChapterId, IEnumerable<long> masterTreasureChestIds)
    {
        var record = QuestChapterAt(masterQuestChapterId);
        _questChapters[masterQuestChapterId] = record with
        {
            MasterTreasureChestIds = [.. record.MasterTreasureChestIds.Union(masterTreasureChestIds)],
        };
    }

    private List<TreasureChestMasterInfo> NewTreasureChestsOf(QuestPlay play, IMasterDataProvider masterDataProvider)
    {
        if (!play.IsCleared || play.OpenedTreasureChestIds.Count == 0)
        {
            return [];
        }

        var newIds = play.OpenedTreasureChestIds.Except(QuestChapterAt(play.MasterQuestChapterId).MasterTreasureChestIds).ToHashSet();

        return
        [
            .. masterDataProvider.TreasureChestsOf(play.MasterQuestChapterId)
                .Where(chest => newIds.Contains(chest.MasterTreasureChestId))
                .Where(chest => IsKept(chest.MasterRewardGroupId, masterDataProvider)),
        ];
    }
}
