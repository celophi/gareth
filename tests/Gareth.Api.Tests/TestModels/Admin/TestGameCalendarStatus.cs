namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestGameCalendarStatus
{
    public required int WeeksBack { get; init; }

    public required DateOnly GameDate { get; init; }

    public required IReadOnlyList<TestScheduledEventSummary> Events { get; init; }

    public required DateTimeOffset? StartsOverAt { get; init; }

    public required IReadOnlyList<TestScheduledHarvestSummary> Harvests { get; init; }
}
