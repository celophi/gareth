using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record ExchangeDataModel
{
    [BsonElement("masterExchangeItemId")]
    public long MasterExchangeItemId { get; init; }

    [BsonElement("count")]
    public int Count { get; init; }

    [BsonElement("countedAt")]
    public long CountedAt { get; init; }
}
