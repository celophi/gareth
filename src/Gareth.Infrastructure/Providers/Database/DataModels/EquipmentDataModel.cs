using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record EquipmentDataModel
{
    [BsonElement("equipmentId")]
    public string EquipmentId { get; init; } = string.Empty;

    [BsonElement("masterEquipmentId")]
    public long MasterEquipmentId { get; init; }

    [BsonElement("rarity")]
    public int Rarity { get; init; }

    [BsonElement("level")]
    public int Level { get; init; } = 1;

    [BsonElement("exp")]
    public int Exp { get; init; }

    [BsonElement("masterEquipmentMainOptionId")]
    public long MasterEquipmentMainOptionId { get; init; }

    [BsonElement("subOptions")]
    public List<EquipmentSubOptionDataModel> SubOptions { get; init; } = [];

    [BsonElement("characterId")]
    public string CharacterId { get; init; } = string.Empty;

    [BsonElement("isLocked")]
    public bool IsLocked { get; init; }

    [BsonElement("registeredAt")]
    public long RegisteredAt { get; init; }
}
