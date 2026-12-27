using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record NoticeDataModel
{
    [BsonId]
    public string Id { get; init; } = string.Empty;

    [BsonElement("title")]
    public string Title { get; init; } = string.Empty;

    [BsonElement("html")]
    public string Html { get; init; } = string.Empty;

    [BsonElement("startsAtUtc")]
    public DateTime StartsAtUtc { get; init; }

    [BsonElement("endsAtUtc")]
    public DateTime? EndsAtUtc { get; init; }
}
