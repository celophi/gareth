using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record AbyssCharacterDataModel
{
    [BsonElement("characterId")]
    public string CharacterId { get; init; } = string.Empty;

    [BsonElement("masterCharacterId")]
    public long MasterCharacterId { get; init; }

    [BsonElement("useCount")]
    public int UseCount { get; init; }
}
