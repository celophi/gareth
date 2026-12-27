using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record CoopRoomHostDataModel
{
    [BsonElement("number")]
    public long Number { get; init; }

    [BsonElement("name")]
    public string Name { get; init; } = string.Empty;

    [BsonElement("level")]
    public int Level { get; init; }

    [BsonElement("masterUserTitleId")]
    public long MasterUserTitleId { get; init; }

    [BsonElement("masterCharacterId")]
    public long MasterCharacterId { get; init; }

    [BsonElement("characterLevel")]
    public int CharacterLevel { get; init; }

    [BsonElement("characterRarity")]
    public int CharacterRarity { get; init; }
}
