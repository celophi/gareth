using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Calendars;

public sealed record ServerCalendar(GameCalendar Current, IReadOnlyList<GameCalendar> Earlier, long Version)
{
    public const int EarlierKept = 8;

    public static ServerCalendar Today { get; } = new(GameCalendar.Today, [], 0);

    public bool IsReplaying { get; init; }

    public DateTimeOffset? StartsOverAt => IsReplaying ? Current.ActualAt(OriginalRun.End) : null;

    public static ServerCalendar OfServer(bool hasPlayers, DateTimeOffset now) => hasPlayers ? Today : Today.ReplayingFromLaunch(now);

    public ServerCalendar ReplayingFromLaunch(DateTimeOffset now) => Showing(OriginalRun.FromLaunch(now)) with { IsReplaying = true };

    public ServerCalendar CaughtUpAt(DateTimeOffset now) =>
        IsReplaying && OriginalRun.IsOverAt(Current.ShownAt(now)) ? ReplayingFromLaunch(now) : this;

    public ServerCalendar ChangedTo(GameCalendar next, DateTimeOffset now)
    {
        var changed = Showing(next);

        return changed.IsReplaying && OriginalRun.IsOverAt(next.ShownAt(now)) ? changed with { IsReplaying = false } : changed;
    }

    public GameCalendar? ClockOf(DateTimeOffset shownSentAt, DateTimeOffset now, TimeSpan tolerance) =>
        new[] { Current }.Concat(Earlier).FirstOrDefault(calendar => (now - calendar.ActualAt(shownSentAt)).Duration() <= tolerance);

    private ServerCalendar Showing(GameCalendar next) =>
        next == Current ? this : this with
        {
            Current = next,
            Earlier = [.. new[] { Current }.Concat(Earlier).Where(calendar => calendar != next).Distinct().Take(EarlierKept)],
        };
}
