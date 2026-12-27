using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.ReceivedRequests;

[BsonIgnoreExtraElements]
internal sealed record ReceivedRequestDataModel
{
    [BsonId]
    public string ContentHash { get; init; } = string.Empty;

    [BsonElement("forgetAt")]
    public DateTime ForgetAt { get; init; }
}
