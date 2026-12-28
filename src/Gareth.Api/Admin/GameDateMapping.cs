using System.Globalization;
using Gareth.Application.Calendars;
using Gareth.Domain.SharedKernel;
using Gareth.Shared;

namespace Gareth.Api.Admin;

public static class GameDateMapping
{
    public static DateOnly? ToDate(this GameDateChange change)
    {
        if (string.Equals(change.GameDate, GameDateChange.Today, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return DateOnly.TryParseExact(change.GameDate, GameDateChange.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new GameException(GameErrorType.GameDateOutOfRange, $"Give the game date as {GameDateChange.DateFormat} or {GameDateChange.Today}.");
    }

    public static GameCalendarStatus ToStatus(this CalendarOverview overview) =>
        new(
            overview.Calendar.Weeks,
            DateOnly.FromDateTime(overview.ShownNow.UtcDateTime),
            [.. overview.Events.Select(scheduled => new ScheduledEventSummary(
                scheduled.Event.MasterQuestEpisodeId,
                EventNames.Of(scheduled.Event.ReleaseLabel),
                scheduled.Event.ReleaseLabel,
                scheduled.Event.OpenAt,
                scheduled.Event.CloseAt,
                scheduled.IsOpen,
                scheduled.Opening is not null))])
        {
            StartsOverAt = overview.StartsOverAt,
            Harvests =
            [
                .. overview.Harvests.Select(scheduled => new ScheduledHarvestSummary(
                    scheduled.Harvest.MasterLotteryShopId,
                    HarvestNames.OfShop(scheduled.Harvest.Name, scheduled.Harvest.MasterLotteryShopId),
                    scheduled.Harvest.OpenAt,
                    scheduled.Harvest.CloseAt,
                    scheduled.IsOpen,
                    scheduled.Opening is not null)),
            ],
        };
}
