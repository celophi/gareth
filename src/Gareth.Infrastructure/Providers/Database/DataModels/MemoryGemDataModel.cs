using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record MemoryGemDataModel
{
    [BsonElement("memoryGemId")]
    public string MemoryGemId { get; init; } = string.Empty;

    [BsonElement("masterMemoryGemId")]
    public long MasterMemoryGemId { get; init; }

    [BsonElement("exp")]
    public int Exp { get; init; }

    [BsonElement("level")]
    public int Level { get; init; } = 1;

    [BsonElement("limitBreakCount")]
    public int LimitBreakCount { get; init; }

    [BsonElement("characterId")]
    public string CharacterId { get; init; } = string.Empty;

    [BsonElement("isLocked")]
    public bool IsLocked { get; init; }

    [BsonElement("registeredAt")]
    public long RegisteredAt { get; init; }
}
