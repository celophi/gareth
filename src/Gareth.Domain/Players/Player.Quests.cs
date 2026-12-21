using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;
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

    public QuestContinueOutcome ContinueQuest(IMasterDataProvider masterDataProvider)
    {
        var masterInfo = masterDataProvider.GetQuestChapter(_questLog.Battle?.MasterQuestChapterId ?? 0);
        var battle = _questLog.Continue(masterInfo);
        _wallet.SpendGems(masterInfo.ContinueGemAmount, $"Continuing chapter {masterInfo.MasterQuestChapterId}");

        return new QuestContinueOutcome(masterInfo.MaxContinueCount - battle.ContinueCount, Gems);
    }

    public void CancelQuest() => _questLog.AbandonBattle();

    public QuestFinishOutcome FinishQuest(
        QuestPlay play, IMasterDataProvider masterDataProvider, IEquipmentLotteryService equipmentLotteryService, DateTimeOffset now)
    {
        var continues = _questLog.ContinuesUsedIn(play.MasterQuestChapterId);
        var (drops, shownDropIds) = _questLog.SettleDrops(play, masterDataProvider);
        _questLog.RecordPlay(play.MasterQuestChapterId, play.IsCleared, play.ClearTime);
        var newTreasureChests = _questLog.OpenTreasureChests(play, masterDataProvider);
        var masterInfo = masterDataProvider.GetQuestChapter(play.MasterQuestChapterId);
        var newMissions = _questLog.AchieveMissions(play, continues, masterInfo, masterDataProvider);
        var record = QuestChapterAt(play.MasterQuestChapterId);
        var isFirstCleared = play.IsCleared && record.ClearCount == 1;
        var clearRewards = play.IsCleared ? masterDataProvider.QuestRewardsOf(masterInfo.ClearMasterRewardGroupId) : [];
        var firstClearRewards = isFirstCleared ? masterDataProvider.QuestRewardsOf(masterInfo.FirstClearMasterRewardGroupId) : [];
        var treasureChestRewards = newTreasureChests.SelectMany(chest => masterDataProvider.QuestRewardsOf(chest.MasterRewardGroupId));
        var dropRewards = drops.SelectMany(drop => masterDataProvider.QuestRewardsOf(drop.MasterRewardGroupId));
        var missionRewards = newMissions.SelectMany(mission => masterDataProvider.QuestRewardsOf(mission.MasterRewardGroupId));
        var towerFloors = isFirstCleared
            ? FloorRewards.ReachedBy(masterInfo, masterDataProvider.TowerClearRewardsOf(masterInfo.MasterQuestEpisodeId), masterDataProvider, now, Region)
            : [];
        var towerRewards = towerFloors.SelectMany(floor => masterDataProvider.QuestRewardsOf(floor.MasterRewardGroupId));
        var abyss = masterDataProvider.AbyssOfEpisode(masterInfo.MasterQuestEpisodeId);
        var abyssRecord = abyss is null ? null : _abyssLog.Finish(abyss, masterInfo, play, PartyCharacters(), now, Region);
        var abyssFloors = abyss is not null && isFirstCleared
            ? FloorRewards.ReachedBy(masterInfo, masterDataProvider.AbyssClearRewardsOf(masterInfo.MasterQuestEpisodeId), masterDataProvider, now, Region)
            : [];
        var abyssRewards = abyssFloors.SelectMany(floor => masterDataProvider.QuestRewardsOf(floor.MasterRewardGroupId));
        var lucre = play.IsCleared ? masterInfo.RewardGold : 0;
        var unitExp = play.IsCleared && !play.IsIgnoreExp ? masterInfo.RewardUnitExp : 0;
        var grownCharacters = GrowParty(unitExp, masterDataProvider);
        var userExp = play.IsCleared ? masterInfo.RewardUserExp : 0;
        GainRankExp(userExp, masterDataProvider, now);
        var usedItems = _wallet.UseItems(play.UsedItems);
        var tutorialItems = ReceiveTutorialGifts();
        var granted = Grant(
            [.. clearRewards, .. firstClearRewards, .. treasureChestRewards, .. dropRewards, .. missionRewards, .. towerRewards, .. abyssRewards],
            lucre,
            equipmentLotteryService,
            masterDataProvider,
            now);
        var (episodeMemoryGems, heldEpisodeMemoryGems) = isFirstCleared && masterInfo.MasterMemoryGemId > 0
            ? KeepMemoryGems([new Balance(masterInfo.MasterMemoryGemId, 1)], masterDataProvider, now)
            : ([], []);
        var missions = TrackMissions(
            [.. BattleCounts(play), .. play.IsCleared ? QuestClearCounts(play, masterInfo, masterDataProvider) : []], masterDataProvider, now);

        return new QuestFinishOutcome(
            this,
            record.ToView(masterInfo),
            isFirstCleared,
            userExp,
            unitExp,
            lucre,
            clearRewards,
            granted with
            {
                Items = [.. granted.Items.Concat(tutorialItems).UnionBy(usedItems, item => item.MasterId)],
                MemoryGems = [.. granted.MemoryGems, .. episodeMemoryGems],
                Gifts = [.. granted.Gifts, .. heldEpisodeMemoryGems],
            },
            shownDropIds,
            grownCharacters,
            [.. newMissions.Select(mission => mission.MasterQuestMissionId)])
        {
            MasterMemoryGemId = episodeMemoryGems.Count + heldEpisodeMemoryGems.Count > 0 ? masterInfo.MasterMemoryGemId : 0,
            Missions = missions,
            TowerClearRewardIds = [.. towerFloors.Select(floor => floor.Id)],
            Abyss = abyssRecord,
            AbyssClearRewardIds = [.. abyssFloors.Select(floor => floor.Id)],
        };
    }

    private static IReadOnlyList<MissionCount> BattleCounts(QuestPlay play) =>
    [
        new MissionCount(MissionTypes.BattleSkill, play.SkillCount),
        new MissionCount(MissionTypes.BattleSpecialAttack, play.SpecialAttackCount),
        new MissionCount(MissionTypes.BattleMaxCombo, play.MaxCombo, KeepsBest: true),
    ];

    private IReadOnlyList<MissionCount> QuestClearCounts(QuestPlay play, QuestChapterMasterInfo masterInfo, IMasterDataProvider masterDataProvider)
    {
        var timeRank = masterDataProvider.FindQuestTimeRank(masterInfo.MasterQuestTimeRankId)?.RankOf(play.ClearTime) ?? 0;
        var wearsMemoryGem = PartyCharacters().Any(member => _memoryGemCase.IdWornBy(member.CharacterId).Length > 0);

        return
        [
            new MissionCount(MissionTypes.QuestClear, 1),
            new MissionCount(MissionTypes.QuestEpisodeTypeClear, 1, mission => mission.TargetIdsA.Contains(masterInfo.EpisodeType)),
            new MissionCount(MissionTypes.QuestClearMemoryGem, wearsMemoryGem ? 1 : 0),
            new MissionCount(MissionTypes.QuestClearTimeRank, 1, mission => timeRank >= mission.ConditionA),
        ];
    }
}
