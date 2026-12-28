using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Calendars;

public interface ICalendarService
{
    GameCalendar Current { get; }

    GameCalendar? ClockOf(DateTimeOffset shownSentAt);

    Task<GameCalendar> CatchUpAsync();

    Task<CalendarOverview> OverviewAsync();

    Task<CalendarOverview> ShowDateAsync(DateOnly? date);

    Task<CalendarOverview> ReplayFromLaunchAsync();

    Task<CalendarOverview> OpenEventAsync(long masterQuestEpisodeId);

    Task<CalendarOverview> OpenHarvestAsync(long masterLotteryShopId);
}
