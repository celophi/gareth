namespace Gareth.Shared;

public record RequestLogEntry(
    DateTimeOffset At,
    string Method,
    string Path,
    int StatusCode,
    double DurationMilliseconds,
    string? PlayerId,
    string? Body = null);
