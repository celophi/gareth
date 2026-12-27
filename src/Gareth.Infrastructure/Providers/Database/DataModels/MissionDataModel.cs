using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record MissionDataModel
{
    [BsonElement("masterMissionId")]
    public long MasterMissionId { get; init; }

    [BsonElement("count")]
    public long Count { get; init; }

    [BsonElement("status")]
    public int Status { get; init; }
}
