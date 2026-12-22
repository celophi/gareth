namespace Gareth.Domain.Operations;

public sealed record RequestRecord(
    DateTimeOffset At,
    string Method,
    string Path,
    int StatusCode,
    TimeSpan Duration,
    string? PlayerId,
    string? Body = null,
    string? ClientAddress = null);
