namespace Gareth.Domain.Providers;

public partial interface IMasterDataProvider
{
    IReadOnlyList<FloorRewardMasterInfo> TowerClearRewardsOf(long masterQuestEpisodeId);

    IReadOnlyList<FloorRewardMasterInfo> AbyssClearRewardsOf(long masterQuestEpisodeId);

    IReadOnlyList<AbyssMasterInfo> Abysses();

    AbyssMasterInfo? FindAbyss(long masterAbyssId);

    AbyssMasterInfo? AbyssOfEpisode(long masterQuestEpisodeId);

    int AbyssRecoveryPriceOf(int sortOrder);
}
