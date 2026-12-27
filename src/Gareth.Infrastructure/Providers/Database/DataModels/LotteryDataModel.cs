using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record LotteryDataModel
{
    [BsonElement("masterLotteryId")]
    public long MasterLotteryId { get; init; }

    [BsonElement("drawCount")]
    public int DrawCount { get; init; }

    [BsonElement("dailyDrawCount")]
    public int DailyDrawCount { get; init; }

    [BsonElement("lastDrawAt")]
    public long LastDrawAt { get; init; }

    [BsonElement("registeredAt")]
    public long RegisteredAt { get; init; }

    [BsonElement("step")]
    public int Step { get; init; }

    [BsonElement("point")]
    public int Point { get; init; }
}
