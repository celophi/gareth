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
        IRandomProvider randomProvider)
    {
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
        QuestPlay play, IMasterDataProvider masterDataProvider, IEquipmentLotteryService equipmentLotteryService)
    {
        var drops = TakeQuestDrops(play, masterDataProvider);
        RecordQuestPlay(play.MasterQuestChapterId, play.IsCleared, play.ClearTime);
        var newTreasureChests = NewTreasureChestsOf(play, masterDataProvider);
        var record = RecordOpenedTreasureChests(
            play.MasterQuestChapterId, newTreasureChests.Select(chest => chest.MasterTreasureChestId));
        var masterInfo = masterDataProvider.GetQuestChapter(play.MasterQuestChapterId);
        var isFirstCleared = play.IsCleared && record.ClearCount == 1;
        var clearRewards = play.IsCleared ? masterDataProvider.QuestRewardsOf(masterInfo.ClearMasterRewardGroupId) : [];
        var firstClearRewards = isFirstCleared ? masterDataProvider.QuestRewardsOf(masterInfo.FirstClearMasterRewardGroupId) : [];
        var treasureChestRewards = newTreasureChests.SelectMany(chest => masterDataProvider.QuestRewardsOf(chest.MasterRewardGroupId));
        var dropRewards = drops.SelectMany(drop => masterDataProvider.QuestRewardsOf(drop.MasterRewardGroupId));
        var lucre = play.IsCleared ? masterInfo.RewardGold : 0;
        var usedItems = Items.Use(play.UsedItems);
        var tutorialItems = ReceiveTutorialGifts();
        var granted = Grant(
            [.. clearRewards, .. firstClearRewards, .. treasureChestRewards, .. dropRewards], lucre, equipmentLotteryService);

        return new QuestFinishOutcome(
            this,
            record.ToView(masterInfo),
            isFirstCleared,
            play.IsCleared ? masterInfo.RewardUserExp : 0,
            play.IsCleared ? masterInfo.RewardUnitExp : 0,
            lucre,
            clearRewards,
            granted with { Items = [.. granted.Items.Concat(tutorialItems).UnionBy(usedItems, item => item.MasterId)] },
            [.. drops.Select(drop => drop.MasterQuestDropId)]);
    }

    private static bool IsKept(long masterRewardGroupId, IMasterDataProvider masterDataProvider) =>
        masterDataProvider.QuestRewardsOf(masterRewardGroupId) is { Count: > 0 } rewards && rewards.All(reward => reward.IsKept);

    private List<QuestDropMasterInfo> TakeQuestDrops(QuestPlay play, IMasterDataProvider masterDataProvider)
    {
        var battle = QuestBattle;
        QuestBattle = null;

        if (!play.IsCleared || battle is null || battle.MasterQuestChapterId != play.MasterQuestChapterId)
        {
            return [];
        }

        return
        [
            .. play.DefeatedEnemies
                .DistinctBy(enemy => enemy.EnemyId)
                .SelectMany(enemy => Enumerable
                    .Repeat(battle.DropsOf(enemy.EnemyId), Math.Clamp(enemy.DefeatCount, 0, MostDefeatsPaid))
                    .SelectMany(dropIds => dropIds))
                .Select(masterDataProvider.FindQuestDrop)
                .OfType<QuestDropMasterInfo>(),
        ];
    }

    private void RecordQuestPlay(long masterQuestChapterId, bool cleared, int clearTime) =>
        _questChapters[masterQuestChapterId] = QuestChapterAt(masterQuestChapterId).Played(cleared, clearTime);

    private QuestChapterRecord RecordOpenedTreasureChests(long masterQuestChapterId, IEnumerable<long> masterTreasureChestIds)
    {
        var record = QuestChapterAt(masterQuestChapterId);
        _questChapters[masterQuestChapterId] = record with
        {
            MasterTreasureChestIds = [.. record.MasterTreasureChestIds.Union(masterTreasureChestIds)],
        };

        return _questChapters[masterQuestChapterId];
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
