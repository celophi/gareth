namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    QuestChapterMasterInfo GetQuestChapter(long masterQuestChapterId);

    IReadOnlyList<QuestChapterMasterInfo> QuestChaptersOf(long masterQuestEpisodeId);

    IReadOnlyList<QuestRewardMasterInfo> QuestRewardsOf(long masterRewardGroupId);

    IReadOnlyList<QuestRewardMasterInfo> TutorialRewardsOf(long masterTutorialId);

    IReadOnlyList<TreasureChestMasterInfo> TreasureChestsOf(long masterQuestChapterId);

    IReadOnlyList<QuestDropMasterInfo> QuestDropsOf(long masterQuestDropGroupId);

    QuestDropMasterInfo? FindQuestDrop(long masterQuestDropId);

    IReadOnlyList<QuestMissionMasterInfo> QuestMissionsOf(int masterQuestMissionGroupId);

    QuestTimeRankMasterInfo? FindQuestTimeRank(long masterQuestTimeRankId);

    IReadOnlyList<QuestBonusMasterInfo> QuestBonusesOf(long masterQuestEpisodeId);

    QuestRewardMasterInfo? FindReward(long masterRewardId);

    IReadOnlyList<QuestCampaignMasterInfo> QuestCampaignsOf(long masterQuestChapterId, long masterQuestEpisodeId);
}
