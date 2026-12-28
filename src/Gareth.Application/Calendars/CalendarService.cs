using Gareth.Application.Saving;
using Gareth.Domain.Calendars;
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

    public Task<GameCalendar> CatchUpAsync() =>
        SaveTries.RepeatAsync("The game date", async () =>
        {
            var calendar = calendarProvider.Calendar;
            var caughtUp = calendar.CaughtUpAt(timeProvider.GetUtcNow());
            var isSaved = caughtUp == calendar || await calendarProvider.TrySaveAsync(caughtUp);

            return (caughtUp.Current, isSaved);
        });

    public async Task<CalendarOverview> OverviewAsync()
    {
        await CatchUpAsync();

        return OverviewOf(calendarProvider.Calendar);
    }

    public Task<CalendarOverview> ShowDateAsync(DateOnly? date) =>
        ChangeToAsync(date is { } shown ? GameCalendar.Showing(shown, timeProvider.GetUtcNow()) : GameCalendar.Today);

    public Task<CalendarOverview> ReplayFromLaunchAsync() => ChangeAsync((calendar, now) => calendar.ReplayingFromLaunch(now));

    public Task<CalendarOverview> OpenEventAsync(long masterQuestEpisodeId)
    {
        var scheduled = masterDataProvider.EventSchedule()
            .FirstOrDefault(scheduled => scheduled.MasterQuestEpisodeId == masterQuestEpisodeId)
            ?? throw new GameException(GameErrorType.EventNotFound, $"Episode {masterQuestEpisodeId} is not an event with dates.");

        var opening = GameCalendar.Opening(scheduled.OpenAt, scheduled.CloseAt, timeProvider.GetUtcNow())
            ?? throw new GameException(GameErrorType.EventCannotOpen);

        return ChangeToAsync(opening);
    }

    public Task<CalendarOverview> OpenHarvestAsync(long masterLotteryShopId)
    {
        var scheduled = masterDataProvider.HarvestSchedule()
            .FirstOrDefault(scheduled => scheduled.MasterLotteryShopId == masterLotteryShopId)
            ?? throw new GameException(GameErrorType.HarvestNotFound, $"Shop {masterLotteryShopId} is not a harvest with dates.");

        var opening = GameCalendar.Opening(scheduled.OpenAt, scheduled.CloseAt, timeProvider.GetUtcNow())
            ?? throw new GameException(GameErrorType.HarvestCannotOpen);

        return ChangeToAsync(opening);
    }

    private Task<CalendarOverview> ChangeToAsync(GameCalendar next) => ChangeAsync((calendar, now) => calendar.ChangedTo(next, now));

    private Task<CalendarOverview> ChangeAsync(Func<ServerCalendar, DateTimeOffset, ServerCalendar> change) =>
        SaveTries.RepeatAsync("The game date", async () =>
        {
            var changed = change(calendarProvider.Calendar, timeProvider.GetUtcNow());
            var isSaved = await calendarProvider.TrySaveAsync(changed);

            return (OverviewOf(changed), isSaved);
        });

    private CalendarOverview OverviewOf(ServerCalendar calendar)
    {
        var now = timeProvider.GetUtcNow();
        var shownNow = calendar.Current.ShownAt(now);

        return new CalendarOverview(
            calendar.Current,
            shownNow,
            calendar.StartsOverAt,
            [.. masterDataProvider.EventSchedule().Select(scheduled => new ScheduledEvent(
                scheduled,
                scheduled.IsOpenAt(shownNow),
                GameCalendar.Opening(scheduled.OpenAt, scheduled.CloseAt, now)))],
            [.. masterDataProvider.HarvestSchedule().Select(scheduled => new ScheduledHarvest(
                scheduled,
                scheduled.IsOpenAt(shownNow),
                GameCalendar.Opening(scheduled.OpenAt, scheduled.CloseAt, now)))]);
    }
}
