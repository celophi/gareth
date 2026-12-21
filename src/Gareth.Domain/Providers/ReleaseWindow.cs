using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers;

public sealed record ReleaseWindow(DateTime? OpenAt, DateTime? CloseAt, bool IsLocal)
{
    public static ReleaseWindow Always { get; } = new(null, null, false);

    public static ReleaseWindow Never { get; } = new(DateTime.MaxValue, null, false);

    public bool IsOpenAt(DateTimeOffset now, GameRegion region) =>
        (OpenAt is not { } open || now >= InstantOf(open, region)) && (CloseAt is not { } close || now <= InstantOf(close, region));

    public bool HasOpenedBy(DateTimeOffset now, GameRegion region) => OpenAt is not { } open || now >= InstantOf(open, region);

    private DateTimeOffset InstantOf(DateTime time, GameRegion region) =>
        time == DateTime.MaxValue ? DateTimeOffset.MaxValue : new DateTimeOffset(time, IsLocal ? region.UtcOffset : TimeSpan.Zero);
}
