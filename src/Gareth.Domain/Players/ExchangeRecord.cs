using Gareth.Domain.Exchanges;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed record ExchangeRecord(long MasterExchangeItemId, int Count, DateTimeOffset CountedAt)
{
    public int CountAt(int resetType, DateTimeOffset now, GameRegion region) =>
        ExchangePeriod.StartOf(resetType, CountedAt, region) == ExchangePeriod.StartOf(resetType, now, region) ? Count : 0;
}
