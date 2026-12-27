using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record AbyssDataModel
{
    [BsonElement("masterAbyssId")]
    public long MasterAbyssId { get; init; }

    [BsonElement("isChallenging")]
    public bool IsChallenging { get; init; }

    [BsonElement("isSectionStarted")]
    public bool IsSectionStarted { get; init; }

    [BsonElement("clearedSectionQuestNumber")]
    public int ClearedSectionQuestNumber { get; init; }

    [BsonElement("bossDamage")]
    public int BossDamage { get; init; }

    [BsonElement("questStage")]
    public int QuestStage { get; init; }

    [BsonElement("maxMasterQuestChapterId")]
    public long MaxMasterQuestChapterId { get; init; }

    [BsonElement("cursorMasterQuestChapterId")]
    public long CursorMasterQuestChapterId { get; init; }

    [BsonElement("checkpointMasterQuestChapterId")]
    public long CheckpointMasterQuestChapterId { get; init; }

    [BsonElement("startedAt")]
    public long? StartedAt { get; init; }

    [BsonElement("challengeCount")]
    public int ChallengeCount { get; init; }

    [BsonElement("recoveryChallengeCount")]
    public int RecoveryChallengeCount { get; init; }

    [BsonElement("dailyRecoveryChallengeCount")]
    public int DailyRecoveryChallengeCount { get; init; }

    [BsonElement("lastChallengedAt")]
    public long? LastChallengedAt { get; init; }

    [BsonElement("lastRecoveredAt")]
    public long? LastRecoveredAt { get; init; }

    [BsonElement("characters")]
    public List<AbyssCharacterDataModel> Characters { get; init; } = [];
}
