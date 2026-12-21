using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Calendars;

public interface ICalendarService
{
    GameCalendar Current { get; }

    GameCalendar? ClockOf(DateTimeOffset shownSentAt);

    CalendarOverview Overview();

    Task<CalendarOverview> ShowTodayAsync();

    Task<CalendarOverview> ShowDateAsync(DateOnly date);

    Task<CalendarOverview> OpenEventAsync(long masterQuestEpisodeId);
}
