using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record NoticeImageDataModel
{
    [BsonId]
    public string Id { get; init; } = string.Empty;

    [BsonElement("noticeId")]
    public string NoticeId { get; init; } = string.Empty;

    [BsonElement("contentType")]
    public string ContentType { get; init; } = string.Empty;

    [BsonElement("data")]
    public byte[] Data { get; init; } = [];
}
