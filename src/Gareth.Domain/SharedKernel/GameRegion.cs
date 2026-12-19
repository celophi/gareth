namespace Gareth.Domain.SharedKernel;

public sealed record GameRegion(string Code, TimeSpan UtcOffset)
{
    private static readonly TimeSpan DayChange = TimeSpan.FromHours(4);

    public static GameRegion Americas { get; } = new("us", TimeSpan.FromHours(-8));

    public static GameRegion Europe { get; } = new("eu", TimeSpan.Zero);

    public static GameRegion AsiaPacific { get; } = new("ap", TimeSpan.FromHours(9));

    public static IReadOnlyList<GameRegion> All { get; } = [Americas, Europe, AsiaPacific];

    public static GameRegion? FromCode(string? code) => All.FirstOrDefault(region => region.Code == code);

    public DateTime GameDateOf(DateTimeOffset at) => (at.ToOffset(UtcOffset) - DayChange).DateTime.Date;
}
