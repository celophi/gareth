using Gareth.Domain.Equipments;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int MostDefeatsPaid = QuestLog.MostDefeatsPaid;

    public QuestChapterRecord QuestChapterAt(long masterQuestChapterId) => _questLog.ChapterAt(masterQuestChapterId);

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

        return _questLog.BeginBattle(masterQuestChapterId, enemies, masterDataProvider, randomProvider);
    }

    public QuestFinishOutcome FinishQuest(
        QuestPlay play, IMasterDataProvider masterDataProvider, IEquipmentLotteryService equipmentLotteryService, DateTimeOffset now)
    {
        var (drops, shownDropIds) = _questLog.SettleDrops(play, masterDataProvider);
        _questLog.RecordPlay(play.MasterQuestChapterId, play.IsCleared, play.ClearTime);
        var newTreasureChests = _questLog.OpenTreasureChests(play, masterDataProvider);
        var masterInfo = masterDataProvider.GetQuestChapter(play.MasterQuestChapterId);
        var newMissions = _questLog.AchieveMissions(play, masterInfo, masterDataProvider);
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
        var usedItems = _wallet.UseItems(play.UsedItems);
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
}
