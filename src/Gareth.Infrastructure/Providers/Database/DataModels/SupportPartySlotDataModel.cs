using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record SupportPartySlotDataModel
{
    [BsonElement("attribute")]
    public int Attribute { get; init; }

    [BsonElement("characterId")]
    public string CharacterId { get; init; } = string.Empty;

    [BsonElement("score")]
    public long Score { get; init; }
}
