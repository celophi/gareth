using Gareth.Domain.Equipments;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public QuestChapterRecord QuestChapterAt(long masterQuestChapterId) =>
        _questChapters.GetValueOrDefault(masterQuestChapterId, QuestChapterRecord.Unplayed(masterQuestChapterId));

    public QuestFinishOutcome FinishQuest(
        QuestPlay play, IMasterDataProvider masterDataProvider, IEquipmentLotteryService equipmentLotteryService)
    {
        RecordQuestPlay(play.MasterQuestChapterId, play.IsCleared, play.ClearTime);
        var newTreasureChests = NewTreasureChestsOf(play, masterDataProvider);
        var record = RecordOpenedTreasureChests(
            play.MasterQuestChapterId, newTreasureChests.Select(chest => chest.MasterTreasureChestId));
        var masterInfo = masterDataProvider.GetQuestChapter(play.MasterQuestChapterId);
        var isFirstCleared = play.IsCleared && record.ClearCount == 1;
        var clearRewards = play.IsCleared ? masterDataProvider.QuestRewardsOf(masterInfo.ClearMasterRewardGroupId) : [];
        var firstClearRewards = isFirstCleared ? masterDataProvider.QuestRewardsOf(masterInfo.FirstClearMasterRewardGroupId) : [];
        var treasureChestRewards = newTreasureChests.SelectMany(chest => masterDataProvider.QuestRewardsOf(chest.MasterRewardGroupId));
        var lucre = play.IsCleared ? masterInfo.RewardGold : 0;
        var usedItems = Items.Use(play.UsedItems);
        var tutorialItems = ReceiveTutorialGifts();
        var granted = Grant([.. clearRewards, .. firstClearRewards, .. treasureChestRewards], lucre, equipmentLotteryService);

        return new QuestFinishOutcome(
            this,
            record.ToView(masterInfo),
            isFirstCleared,
            play.IsCleared ? masterInfo.RewardUserExp : 0,
            play.IsCleared ? masterInfo.RewardUnitExp : 0,
            lucre,
            clearRewards,
            granted with { Items = [.. granted.Items.Concat(tutorialItems).UnionBy(usedItems, item => item.MasterId)] });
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
                .Where(chest => masterDataProvider.QuestRewardsOf(chest.MasterRewardGroupId) is { Count: > 0 } rewards
                    && rewards.All(reward => reward.IsKept)),
        ];
    }
}
