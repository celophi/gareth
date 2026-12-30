using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record QuestChapterDataModel
{
    [BsonElement("masterQuestChapterId")]
    public long MasterQuestChapterId { get; init; }

    [BsonElement("playCount")]
    public int PlayCount { get; init; }

    [BsonElement("clearCount")]
    public int ClearCount { get; init; }

    [BsonElement("coopClearCount")]
    public int CoopClearCount { get; init; }

    [BsonElement("clearTime")]
    public int ClearTime { get; init; }

    [BsonElement("treasureChestIds")]
    public List<long> TreasureChestIds { get; init; } = [];

    [BsonElement("clearedMissionIds")]
    public List<long> ClearedMissionIds { get; init; } = [];
}
