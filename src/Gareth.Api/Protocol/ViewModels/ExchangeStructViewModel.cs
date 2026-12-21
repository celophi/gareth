using Gareth.Domain.Exchanges;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record ExchangeStructViewModel(long MasterExchangeItemId, int Count, long CountedAt)
{
    public static ExchangeStructViewModel From(ExchangeRecord exchange) =>
        new(exchange.MasterExchangeItemId, exchange.Count, exchange.CountedAt.ToUnixTimeSeconds());
}
