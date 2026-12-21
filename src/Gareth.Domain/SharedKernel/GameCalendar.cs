namespace Gareth.Domain.SharedKernel;

public sealed record GameCalendar(TimeSpan Shift)
{
    public const int MaxWeeksBack = 5200;

    private const int DaysInWeek = 7;

    public static GameCalendar Today { get; } = new(TimeSpan.Zero);

    public int Weeks => (int)(Shift.TotalDays / DaysInWeek);

    public static GameCalendar WeeksBack(int weeks) => new(TimeSpan.FromDays(DaysInWeek * weeks));

    public static GameCalendar Showing(DateOnly date, DateTimeOffset now)
    {
        var days = DateOnly.FromDateTime(now.UtcDateTime).DayNumber - date.DayNumber;
        var weeks = (int)Math.Round(days / (double)DaysInWeek, MidpointRounding.AwayFromZero);
        return weeks is >= 0 and <= MaxWeeksBack
            ? WeeksBack(weeks)
            : throw new GameException(GameErrorType.GameDateOutOfRange, $"{date:yyyy-MM-dd} is not a date the game can show.");
    }

    public static GameCalendar? Opening(DateTimeOffset openAt, DateTimeOffset? closeAt, DateTimeOffset now)
    {
        if (now < openAt)
        {
            return null;
        }

        var calendar = WeeksBack((int)((now - openAt).TotalDays / DaysInWeek));
        return calendar.Weeks <= MaxWeeksBack && (closeAt is not { } close || calendar.ShownAt(now) <= close) ? calendar : null;
    }

    public DateTimeOffset ShownAt(DateTimeOffset actual) => actual - Shift;

    public DateTimeOffset ActualAt(DateTimeOffset shown) => shown + Shift;

    public DateTime ActualAt(DateTime shown) => shown == DateTime.MaxValue ? shown : shown + Shift;
}
