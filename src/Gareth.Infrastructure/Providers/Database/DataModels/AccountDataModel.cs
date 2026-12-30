using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record AccountDataModel
{
    [BsonId]
    public long Number { get; init; }

    [BsonElement("uuid")]
    public string Uuid { get; init; } = string.Empty;

    [BsonElement("movingUuid")]
    [BsonIgnoreIfNull]
    public string? MovingUuid { get; init; }

    [BsonElement("deviceId")]
    public string DeviceId { get; init; } = string.Empty;

    [BsonElement("devicePublicKey")]
    public string DevicePublicKey { get; init; } = string.Empty;

    [BsonElement("registeredAt")]
    public long RegisteredAt { get; init; }
}
