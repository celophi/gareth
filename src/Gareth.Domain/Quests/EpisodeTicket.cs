using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Quests;

public sealed record EpisodeTicket(long MasterQuestEpisodeId, int ConsumedCount, DateTimeOffset? LastConsumedAt)
{
    public static EpisodeTicket Fresh(long masterQuestEpisodeId) => new(masterQuestEpisodeId, 0, null);

    public int ConsumedIn(EpisodePlayLimitMasterInfo limit, DateTimeOffset now, GameRegion region) =>
        LastConsumedAt is { } last && EpisodePeriod.StartOf(limit.Reset, last, region) == EpisodePeriod.StartOf(limit.Reset, now, region)
            ? ConsumedCount
            : 0;

    public int RemainingIn(EpisodePlayLimitMasterInfo limit, DateTimeOffset now, GameRegion region) =>
        Math.Max(limit.DefaultPlayCount - ConsumedIn(limit, now, region), 0);

    public EpisodeTicket Consume(EpisodePlayLimitMasterInfo limit, DateTimeOffset now, GameRegion region) =>
        this with { ConsumedCount = ConsumedIn(limit, now, region) + 1, LastConsumedAt = now };
}
