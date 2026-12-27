using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record ManaBoardDataModel
{
    [BsonElement("characterId")]
    public string CharacterId { get; init; } = string.Empty;

    [BsonElement("unlockedPanelIds")]
    public List<long> UnlockedPanelIds { get; init; } = [];
}
