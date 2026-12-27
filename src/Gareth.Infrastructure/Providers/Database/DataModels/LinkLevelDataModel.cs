using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record LinkLevelDataModel
{
    [BsonElement("masterIdentityId")]
    public long MasterIdentityId { get; init; }

    [BsonElement("exp")]
    public int Exp { get; init; }

    [BsonElement("level")]
    public int Level { get; init; }

    [BsonElement("receivedLevel")]
    public int ReceivedLevel { get; init; }

    [BsonElement("isConfirmed")]
    public bool IsConfirmed { get; init; }
}
