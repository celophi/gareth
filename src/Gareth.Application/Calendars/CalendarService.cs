using Gareth.Application.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Calendars;

internal class CalendarService(
    IServerCalendarProvider calendarProvider,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : ICalendarService
{
    public GameCalendar Current => calendarProvider.Calendar.Current;

    public GameCalendar? ClockOf(DateTimeOffset shownSentAt) =>
        calendarProvider.Calendar.ClockOf(shownSentAt, timeProvider.GetUtcNow(), IdentityService.ClockTolerance);

    public CalendarOverview Overview() => OverviewOf(Current);

    public Task<CalendarOverview> ShowTodayAsync() => ChangeToAsync(GameCalendar.Today);

    public Task<CalendarOverview> ShowDateAsync(DateOnly date) =>
        ChangeToAsync(GameCalendar.Showing(date, timeProvider.GetUtcNow()));

    public Task<CalendarOverview> OpenEventAsync(long masterQuestEpisodeId)
    {
        var scheduled = masterDataProvider.EventSchedule()
            .FirstOrDefault(scheduled => scheduled.MasterQuestEpisodeId == masterQuestEpisodeId)
            ?? throw new GameException(GameErrorType.EventNotFound, $"Episode {masterQuestEpisodeId} is not an event with dates.");

        var opening = GameCalendar.Opening(scheduled.OpenAt, scheduled.CloseAt, timeProvider.GetUtcNow())
            ?? throw new GameException(GameErrorType.EventCannotOpen);

        return ChangeToAsync(opening);
    }

    private async Task<CalendarOverview> ChangeToAsync(GameCalendar next)
    {
        await calendarProvider.SaveAsync(calendarProvider.Calendar.ChangedTo(next));
        return OverviewOf(next);
    }

    private CalendarOverview OverviewOf(GameCalendar calendar)
    {
        var now = timeProvider.GetUtcNow();
        var shownNow = calendar.ShownAt(now);

        return new CalendarOverview(
            calendar,
            shownNow,
            [.. masterDataProvider.EventSchedule().Select(scheduled => new ScheduledEvent(
                scheduled,
                scheduled.OpenAt <= shownNow && (scheduled.CloseAt is not { } close || shownNow <= close),
                GameCalendar.Opening(scheduled.OpenAt, scheduled.CloseAt, now)))]);
    }
}
