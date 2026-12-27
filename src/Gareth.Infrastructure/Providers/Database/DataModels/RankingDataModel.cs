using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record RankingDataModel
{
    [BsonElement("masterEventId")]
    public long MasterEventId { get; init; }

    [BsonElement("best")]
    public RankingRunDataModel? Best { get; init; }

    [BsonElement("reportedUserIds")]
    public List<long> ReportedUserIds { get; init; } = [];

    [BsonElement("lastReportedAt")]
    public long? LastReportedAt { get; init; }

    [BsonElement("isRewarded")]
    public bool IsRewarded { get; init; }
}
