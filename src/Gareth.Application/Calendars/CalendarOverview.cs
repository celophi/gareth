using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Calendars;

public sealed record CalendarOverview(
    GameCalendar Calendar,
    DateTimeOffset ShownNow,
    DateTimeOffset? StartsOverAt,
    IReadOnlyList<ScheduledEvent> Events,
    IReadOnlyList<ScheduledHarvest> Harvests);
