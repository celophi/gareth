using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.LoginBonuses;

public sealed record LoginBonusRecord(
    long MasterLoginBonusId,
    int LastReceivedLap,
    int LastReceivedDay,
    DateTimeOffset LastReceivedAt)
{
    public bool WasReceivedOn(DateTimeOffset now, GameRegion region) => region.GameDateOf(LastReceivedAt) == region.GameDateOf(now);
}
