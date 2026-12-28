using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Exchanges;

public sealed class ExchangeLedger(IEnumerable<ExchangeRecord> records)
{
    private readonly Dictionary<long, ExchangeRecord> _records = records.ToDictionary(exchange => exchange.MasterExchangeItemId);

    public static ExchangeLedger Empty => new([]);

    public IReadOnlyCollection<ExchangeRecord> Records => _records.Values;

    internal int CheckExchange(
        ExchangeItemMasterInfo item, int count, IMasterDataProvider masterDataProvider, GameRegion region, DateTimeOffset now)
    {
        if (count <= 0)
        {
            throw new GameException(GameErrorType.ExchangeInvalid, $"Exchange {item.MasterExchangeItemId} asks for {count}.");
        }

        EnsureUnlocked(item, masterDataProvider, region, now);

        var exchanged = CountOf(item, region, now);

        return !item.IsLimited || exchanged + count <= item.LimitCount
            ? exchanged
            : throw new GameException(
                GameErrorType.ExchangeLimitReached,
                $"Exchange {item.MasterExchangeItemId} allows {item.LimitCount}; the player has {exchanged} and asks for {count}.");
    }

    internal ExchangeRecord Record(ExchangeItemMasterInfo item, int count, DateTimeOffset now)
    {
        var record = new ExchangeRecord(item.MasterExchangeItemId, count, now);
        _records[item.MasterExchangeItemId] = record;

        return record;
    }

    private int CountOf(ExchangeItemMasterInfo item, GameRegion region, DateTimeOffset now) =>
        _records.TryGetValue(item.MasterExchangeItemId, out var record) ? record.CountAt(item.ResetType, now, region) : 0;

    private void EnsureUnlocked(ExchangeItemMasterInfo item, IMasterDataProvider masterDataProvider, GameRegion region, DateTimeOffset now)
    {
        if (item.UnlockTargetMasterExchangeItemId == 0)
        {
            return;
        }

        var target = masterDataProvider.FindExchangeItem(item.UnlockTargetMasterExchangeItemId);
        if (target is { IsLimited: true } && CountOf(target, region, now) < target.LimitCount)
        {
            throw new GameException(
                GameErrorType.ExchangeLocked,
                $"Exchange {item.MasterExchangeItemId} opens when exchange {target.MasterExchangeItemId} is sold out.");
        }
    }
}
