using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record RankingUnitDataModel
{
    [BsonElement("masterId")]
    public long MasterId { get; init; }

    [BsonElement("rarity")]
    public int Rarity { get; init; }

    [BsonElement("level")]
    public int Level { get; init; }
}
