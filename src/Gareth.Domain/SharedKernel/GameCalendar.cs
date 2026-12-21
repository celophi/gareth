namespace Gareth.Domain.SharedKernel;

public sealed record GameCalendar(TimeSpan Shift)
{
    public static GameCalendar Today { get; } = new(TimeSpan.Zero);

    public static GameCalendar WeeksBack(int weeks) => new(TimeSpan.FromDays(7 * weeks));

    public DateTimeOffset ShownAt(DateTimeOffset actual) => actual - Shift;

    public DateTimeOffset ActualAt(DateTimeOffset shown) => shown + Shift;

    public DateTime ActualAt(DateTime shown) => shown == DateTime.MaxValue ? shown : shown + Shift;
}
