using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record RankingRunDataModel
{
    [BsonElement("masterQuestEpisodeId")]
    public long MasterQuestEpisodeId { get; init; }

    [BsonElement("masterQuestChapterId")]
    public long MasterQuestChapterId { get; init; }

    [BsonElement("totalScore")]
    public int TotalScore { get; init; }

    [BsonElement("scorePoint")]
    public int ScorePoint { get; init; }

    [BsonElement("clearBonusPoint")]
    public int ClearBonusPoint { get; init; }

    [BsonElement("timeBonusPoint")]
    public int TimeBonusPoint { get; init; }

    [BsonElement("enemyTotalDamage")]
    public int EnemyTotalDamage { get; init; }

    [BsonElement("characterTotalDamage")]
    public int CharacterTotalDamage { get; init; }

    [BsonElement("clearTime")]
    public int ClearTime { get; init; }

    [BsonElement("party")]
    public List<RankingSlotDataModel> Party { get; init; } = [];

    [BsonElement("achievedAt")]
    public long AchievedAt { get; init; }
}
