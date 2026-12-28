namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    IReadOnlyList<EventMasterInfo> Events();

    EventMasterInfo? FindEvent(long masterEventId);

    EventMasterInfo? EventOfEpisode(long masterQuestEpisodeId);

    IReadOnlyList<RankingRewardMasterInfo> RankingRewardsOf(long masterEventId);

    RankingScoreMasterInfo? FindRankingScore(long masterQuestChapterId);

    EpisodePlayLimitMasterInfo? FindPlayLimit(long masterQuestEpisodeId);

    IReadOnlyList<EventScheduleMasterInfo> EventSchedule();
}
