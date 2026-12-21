namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record AbyssDataModel
{
    public long MasterAbyssId { get; init; }

    public bool IsChallenging { get; init; }

    public bool IsSectionStarted { get; init; }

    public int ClearedSectionQuestNumber { get; init; }

    public int BossDamage { get; init; }

    public int QuestStage { get; init; }

    public long MaxMasterQuestChapterId { get; init; }

    public long CursorMasterQuestChapterId { get; init; }

    public long CheckpointMasterQuestChapterId { get; init; }

    public long? StartedAt { get; init; }

    public int ChallengeCount { get; init; }

    public int RecoveryChallengeCount { get; init; }

    public int DailyRecoveryChallengeCount { get; init; }

    public long? LastChallengedAt { get; init; }

    public long? LastRecoveredAt { get; init; }

    public List<AbyssCharacterDataModel> Characters { get; init; } = [];
}
