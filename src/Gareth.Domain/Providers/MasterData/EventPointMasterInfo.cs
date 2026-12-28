using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers.MasterData;

public sealed record EventPointMasterInfo(long MasterPointId, IReadOnlyList<ReleaseWindow> TraderReleases)
{
    public bool IsSpendableAt(DateTimeOffset now, GameRegion region) => TraderReleases.Any(release => release.IsOpenAt(now, region));
}
