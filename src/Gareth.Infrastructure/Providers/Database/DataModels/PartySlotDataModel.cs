using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record PartySlotDataModel
{
    [BsonElement("mainCharacterId")]
    public string MainCharacterId { get; init; } = string.Empty;

    [BsonElement("subCharacterId")]
    public string SubCharacterId { get; init; } = string.Empty;

    [BsonElement("mainScore")]
    public long MainScore { get; init; }

    [BsonElement("subScore")]
    public long SubScore { get; init; }
}
