using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record CounterDataModel
{
    [BsonId]
    public string Id { get; init; } = string.Empty;

    [BsonElement("sequence")]
    public long Sequence { get; init; }
}
