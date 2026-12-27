using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record BalanceDataModel
{
    [BsonElement("masterId")]
    public long MasterId { get; init; }

    [BsonElement("quantity")]
    public int Quantity { get; init; }
}
