using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record EpisodeTicketDataModel
{
    [BsonElement("masterQuestEpisodeId")]
    public long MasterQuestEpisodeId { get; init; }

    [BsonElement("consumedCount")]
    public int ConsumedCount { get; init; }

    [BsonElement("lastConsumedAt")]
    public long? LastConsumedAt { get; init; }
}
