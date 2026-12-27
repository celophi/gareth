using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record CharacterDataModel
{
    [BsonElement("characterId")]
    public string CharacterId { get; init; } = string.Empty;

    [BsonElement("masterCharacterId")]
    public long MasterCharacterId { get; init; }

    [BsonElement("rarity")]
    public int Rarity { get; init; }

    [BsonElement("level")]
    public int Level { get; init; } = 1;

    [BsonElement("exp")]
    public int Exp { get; init; }

    [BsonElement("masterWeaponId")]
    public long MasterWeaponId { get; init; }

    [BsonElement("registeredAt")]
    public long RegisteredAt { get; init; }

    [BsonElement("statusItems")]
    public List<BalanceDataModel> StatusItems { get; init; } = [];

    [BsonElement("strategyIds")]
    public List<long> StrategyIds { get; init; } = [];

    [BsonElement("isLocked")]
    public bool IsLocked { get; init; }

    [BsonElement("limitBreakCount")]
    public int LimitBreakCount { get; init; }
}
