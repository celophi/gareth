namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class UnixTime
{
    public static DateTimeOffset From(long seconds) => DateTimeOffset.FromUnixTimeSeconds(seconds);

    public static DateTimeOffset? FromOrNull(long? seconds) => seconds is { } value ? From(value) : null;
}
