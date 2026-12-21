namespace Gareth.Domain.Providers;

public sealed record EpisodePlayLimitMasterInfo(long MasterQuestEpisodeId, int DefaultPlayCount, PlayCountReset Reset)
{
    public bool IsUnlimited => DefaultPlayCount <= 0;
}
