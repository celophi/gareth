using Gareth.Domain.Exchanges;
using Gareth.Domain.Players;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class ExchangeLedgerMapping
{
    public static PlayerDataModel WithExchangeLedger(this PlayerDataModel data, Player player) => data with
    {
        Exchanges = [.. player.Exchanges.Select(exchange => new ExchangeDataModel
        {
            MasterExchangeItemId = exchange.MasterExchangeItemId,
            Count = exchange.Count,
            CountedAt = exchange.CountedAt.ToUnixTimeSeconds(),
        })],
    };

    public static ExchangeLedger ExchangeLedgerOf(PlayerDataModel data) => new(
        data.Exchanges.Select(exchange => new ExchangeRecord(
            exchange.MasterExchangeItemId, exchange.Count, UnixTime.From(exchange.CountedAt))));
}
