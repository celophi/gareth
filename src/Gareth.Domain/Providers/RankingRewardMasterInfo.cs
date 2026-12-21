namespace Gareth.Domain.Providers;

public sealed record RankingRewardMasterInfo(long MasterEventRankingRewardId, int HighestRank, int LowestRank, long MasterRewardGroupId)
{
    public bool Covers(int rank) => rank >= HighestRank && rank <= LowestRank;
}
