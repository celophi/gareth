using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Calendars;

public sealed record ServerCalendar(GameCalendar Current, IReadOnlyList<GameCalendar> Earlier, long Version)
{
    public const int EarlierKept = 8;

    public static ServerCalendar Today { get; } = new(GameCalendar.Today, [], 0);

    public ServerCalendar ChangedTo(GameCalendar next) =>
        next == Current ? this : this with
        {
            Current = next,
            Earlier = [.. new[] { Current }.Concat(Earlier).Where(calendar => calendar != next).Distinct().Take(EarlierKept)],
        };

    public GameCalendar? ClockOf(DateTimeOffset shownSentAt, DateTimeOffset now, TimeSpan tolerance) =>
        new[] { Current }.Concat(Earlier).FirstOrDefault(calendar => (now - calendar.ActualAt(shownSentAt)).Duration() <= tolerance);
}
