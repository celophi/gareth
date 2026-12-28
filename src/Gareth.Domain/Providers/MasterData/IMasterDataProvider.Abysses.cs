namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    IReadOnlyList<FloorRewardMasterInfo> TowerClearRewardsOf(long masterQuestEpisodeId);

    IReadOnlyList<FloorRewardMasterInfo> AbyssClearRewardsOf(long masterQuestEpisodeId);

    IReadOnlyList<AbyssMasterInfo> Abysses();

    AbyssMasterInfo? FindAbyss(long masterAbyssId);

    AbyssMasterInfo? AbyssOfEpisode(long masterQuestEpisodeId);

    int AbyssRecoveryPriceOf(int sortOrder);
}
