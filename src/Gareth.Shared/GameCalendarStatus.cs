namespace Gareth.Shared;

public sealed record GameCalendarStatus(int WeeksBack, DateOnly GameDate, IReadOnlyList<ScheduledEventSummary> Events)
{
    public DateTimeOffset? StartsOverAt { get; init; }

    public IReadOnlyList<ScheduledHarvestSummary> Harvests { get; init; } = Array.Empty<ScheduledHarvestSummary>();
}
