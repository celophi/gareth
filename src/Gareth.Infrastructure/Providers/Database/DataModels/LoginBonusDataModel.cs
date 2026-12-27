using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record LoginBonusDataModel
{
    [BsonElement("masterLoginBonusId")]
    public long MasterLoginBonusId { get; init; }

    [BsonElement("lastReceivedLap")]
    public int LastReceivedLap { get; init; }

    [BsonElement("lastReceivedDay")]
    public int LastReceivedDay { get; init; }

    [BsonElement("lastReceivedAt")]
    public long LastReceivedAt { get; init; }
}
