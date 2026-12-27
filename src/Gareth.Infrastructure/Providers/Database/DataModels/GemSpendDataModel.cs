using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record GemSpendDataModel
{
    [BsonElement("amount")]
    public int Amount { get; init; }

    [BsonElement("purpose")]
    public string Purpose { get; init; } = string.Empty;

    [BsonElement("spentAt")]
    public long SpentAt { get; init; }
}
