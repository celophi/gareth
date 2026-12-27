using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record EquipmentSubOptionDataModel
{
    [BsonElement("masterEquipmentSubOptionId")]
    public long MasterEquipmentSubOptionId { get; init; }

    [BsonElement("value")]
    public int Value { get; init; }

    [BsonElement("valueUpCount")]
    public int ValueUpCount { get; init; }

    [BsonElement("isDefault")]
    public bool IsDefault { get; init; }

    [BsonElement("isHighStatus")]
    public bool IsHighStatus { get; init; }
}
