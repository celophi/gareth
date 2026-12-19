namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record ExchangeDataModel
{
    public long MasterExchangeItemId { get; init; }

    public int Count { get; init; }

    public long CountedAt { get; init; }
}
