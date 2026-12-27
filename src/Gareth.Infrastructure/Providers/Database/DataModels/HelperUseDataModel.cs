using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record HelperUseDataModel
{
    [BsonElement("friend")]
    public long Friend { get; init; }

    [BsonElement("count")]
    public int Count { get; init; }

    [BsonElement("lastUsedAt")]
    public long LastUsedAt { get; init; }
}
