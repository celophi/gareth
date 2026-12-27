using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record MultiPartySlotDataModel
{
    [BsonElement("characterId")]
    public string CharacterId { get; init; } = string.Empty;

    [BsonElement("score")]
    public long Score { get; init; }
}
