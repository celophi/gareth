namespace Gareth.Shared;

public sealed record GameCalendarStatus(int WeeksBack, DateOnly GameDate, IReadOnlyList<ScheduledEventSummary> Events);
