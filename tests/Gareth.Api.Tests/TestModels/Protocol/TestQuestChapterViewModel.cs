namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestQuestChapterViewModel
{
    public required long MasterQuestChapterId { get; init; }

    public required long MasterQuestEpisodeId { get; init; }

    public required IReadOnlyList<long> ClearedMasterQuestMissionIds { get; init; }

    public required IReadOnlyList<long> MasterTreasureChestIds { get; init; }

    public required int PlayCount { get; init; }

    public required int ClearCount { get; init; }

    public required int ClearTime { get; init; }

    public required long ExpiredAt { get; init; }
}
