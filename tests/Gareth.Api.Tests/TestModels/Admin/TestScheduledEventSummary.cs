namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestScheduledEventSummary
{
    public required long MasterQuestEpisodeId { get; init; }

    public required string Name { get; init; }

    public required string ReleaseLabel { get; init; }

    public required DateTimeOffset OpenAt { get; init; }

    public required DateTimeOffset? CloseAt { get; init; }

    public required bool IsOpen { get; init; }

    public required bool CanOpen { get; init; }
}
