namespace Gareth.Shared;

public sealed record RequestLogEntry(
    DateTimeOffset At,
    string Method,
    string Path,
    int StatusCode,
    double DurationMilliseconds,
    string? PlayerId,
    string? Body = null,
    string? ClientAddress = null);
