using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record CalendarDataModel
{
    [BsonId]
    public string Id { get; init; } = string.Empty;

    [BsonElement("shiftWeeks")]
    public int ShiftWeeks { get; init; }

    [BsonElement("earlierShiftWeeks")]
    public List<int> EarlierShiftWeeks { get; init; } = [];
}
