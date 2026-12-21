namespace Gareth.Domain.Tests.Common;

public static class Defaults
{
    public const long AccountNumber = 1;
    public static readonly DateTimeOffset UtcNow = new(2026, 12, 13, 9, 30, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset RegisteredAt = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
}
