using Gareth.Application.Saving;
using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Calendars;

internal class CalendarService(
    IServerCalendarProvider calendarProvider,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : ICalendarService
{
    public GameCalendar Current => calendarProvider.Calendar.Current;

    public GameCalendar? ClockOf(DateTimeOffset shownSentAt) =>
        calendarProvider.Calendar.ClockOf(shownSentAt, timeProvider.GetUtcNow(), RequestSignature.ClockTolerance);

    public CalendarOverview Overview() => OverviewOf(Current);

    public Task<CalendarOverview> ShowDateAsync(DateOnly? date) =>
        ChangeToAsync(date is { } shown ? GameCalendar.Showing(shown, timeProvider.GetUtcNow()) : GameCalendar.Today);

    public Task<CalendarOverview> OpenEventAsync(long masterQuestEpisodeId)
    {
        var scheduled = masterDataProvider.EventSchedule()
            .FirstOrDefault(scheduled => scheduled.MasterQuestEpisodeId == masterQuestEpisodeId)
            ?? throw new GameException(GameErrorType.EventNotFound, $"Episode {masterQuestEpisodeId} is not an event with dates.");

        var opening = GameCalendar.Opening(scheduled.OpenAt, scheduled.CloseAt, timeProvider.GetUtcNow())
            ?? throw new GameException(GameErrorType.EventCannotOpen);

        return ChangeToAsync(opening);
    }

    private Task<CalendarOverview> ChangeToAsync(GameCalendar next) =>
        SaveTries.RepeatAsync("The game date", async () =>
        {
            var isSaved = await calendarProvider.TrySaveAsync(calendarProvider.Calendar.ChangedTo(next));

            return (OverviewOf(next), isSaved);
        });

    private CalendarOverview OverviewOf(GameCalendar calendar)
    {
        var now = timeProvider.GetUtcNow();
        var shownNow = calendar.ShownAt(now);

        return new CalendarOverview(
            calendar,
            shownNow,
            [.. masterDataProvider.EventSchedule().Select(scheduled => new ScheduledEvent(
                scheduled,
                scheduled.IsOpenAt(shownNow),
                GameCalendar.Opening(scheduled.OpenAt, scheduled.CloseAt, now)))]);
    }
}
