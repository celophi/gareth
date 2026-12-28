using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Calendars;

public static class OriginalRun
{
    public static DateTimeOffset Launch { get; } = new(2022, 4, 27, 6, 0, 0, TimeSpan.Zero);

    public static DateTimeOffset End { get; } = new(2023, 5, 15, 6, 0, 0, TimeSpan.Zero);

    public static bool IsOverAt(DateTimeOffset shown) => shown >= End;

    public static GameCalendar FromLaunch(DateTimeOffset now) =>
        GameCalendar.Opening(Launch, End, now)
            ?? throw new GameException(GameErrorType.GameDateOutOfRange, "The server's clock is set to before the game came out.");
}
