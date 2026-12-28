namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestAbyssViewModel
{
    public required long MasterAbyssId { get; init; }

    public required bool IsChallenging { get; init; }

    public required bool IsSectionStarted { get; init; }

    public required int ClearedSectionQuestNumber { get; init; }

    public required int BossDamage { get; init; }

    public required int QuestStage { get; init; }

    public required long MaxMasterQuestChapterId { get; init; }

    public required long CursorMasterQuestChapterId { get; init; }

    public required long AbyssStartedAt { get; init; }
}
