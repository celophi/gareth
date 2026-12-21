namespace Gareth.Infrastructure.Calendars;

public sealed record CalendarOptions
{
    public const string Section = "Calendar";

    public const int MaxShiftWeeks = 5200;

    public int ShiftWeeks { get; init; }
}
