using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record RankingSlotDataModel
{
    [BsonElement("mainCharacter")]
    public RankingUnitDataModel MainCharacter { get; init; } = new();

    [BsonElement("mainMemoryGem")]
    public RankingUnitDataModel MainMemoryGem { get; init; } = new();

    [BsonElement("subCharacter")]
    public RankingUnitDataModel SubCharacter { get; init; } = new();

    [BsonElement("subMemoryGem")]
    public RankingUnitDataModel SubMemoryGem { get; init; } = new();
}
