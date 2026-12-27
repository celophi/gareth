using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record FriendshipDataModel
{
    [BsonId]
    public string Id { get; init; } = string.Empty;

    [BsonElement("pair")]
    public string Pair { get; init; } = string.Empty;

    [BsonElement("applicant")]
    public long Applicant { get; init; }

    [BsonElement("target")]
    public long Target { get; init; }

    [BsonElement("appliedAt")]
    public long AppliedAt { get; init; }

    [BsonElement("approvedAt")]
    public long? ApprovedAt { get; init; }
}
