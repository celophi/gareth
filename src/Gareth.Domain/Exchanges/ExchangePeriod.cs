using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Exchanges;

internal static class ExchangePeriod
{
    private const int DailyReset = 1;
    private const int WeeklyReset = 2;
    private const int MonthlyReset = 3;

    public static DateTime StartOf(int resetType, DateTimeOffset at, GameRegion region)
    {
        var gameDate = region.GameDateOf(at);

        return resetType switch
        {
            DailyReset => gameDate,
            WeeklyReset => gameDate.AddDays(-(((int)gameDate.DayOfWeek - (int)DayOfWeek.Friday + 7) % 7)),
            MonthlyReset => new DateTime(gameDate.Year, gameDate.Month, 1, 0, 0, 0, DateTimeKind.Unspecified),
            _ => DateTime.MinValue,
        };
    }
}
