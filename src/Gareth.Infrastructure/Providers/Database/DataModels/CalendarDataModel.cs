using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record CalendarDataModel : IVersionedDataModel
{
    [BsonId]
    public string Id { get; init; } = string.Empty;

    [BsonElement("shiftWeeks")]
    public int ShiftWeeks { get; init; }

    [BsonElement("earlierShiftWeeks")]
    public List<int> EarlierShiftWeeks { get; init; } = [];

    [BsonElement("isReplaying")]
    public bool IsReplaying { get; init; }

    [BsonElement("version")]
    public long Version { get; init; }
}
