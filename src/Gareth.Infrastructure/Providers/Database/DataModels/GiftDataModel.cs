using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record GiftDataModel
{
    [BsonElement("giftId")]
    public string GiftId { get; init; } = string.Empty;

    [BsonElement("rewardType")]
    public int RewardType { get; init; }

    [BsonElement("itemId")]
    public long ItemId { get; init; }

    [BsonElement("itemCount")]
    public int ItemCount { get; init; }

    [BsonElement("masterReasonId")]
    public long MasterReasonId { get; init; }

    [BsonElement("registeredAt")]
    public long RegisteredAt { get; init; }

    [BsonElement("receivedAt")]
    public long? ReceivedAt { get; init; }
}
