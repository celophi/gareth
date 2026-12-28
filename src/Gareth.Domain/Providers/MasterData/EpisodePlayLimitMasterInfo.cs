namespace Gareth.Domain.Providers.MasterData;

public sealed record EpisodePlayLimitMasterInfo(long MasterQuestEpisodeId, int DefaultPlayCount, PlayCountReset Reset)
{
    public bool IsUnlimited => DefaultPlayCount <= 0;
}
