using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record StaminaDataModel
{
    [BsonElement("quantity")]
    public int Quantity { get; init; }

    [BsonElement("lastUpdatedAt")]
    public long LastUpdatedAt { get; init; }

    [BsonElement("recoveryCountByGem")]
    public int RecoveryCountByGem { get; init; }

    [BsonElement("recoveryCountByItem")]
    public int RecoveryCountByItem { get; init; }

    [BsonElement("lastRecoveredAt")]
    public long? LastRecoveredAt { get; init; }
}
