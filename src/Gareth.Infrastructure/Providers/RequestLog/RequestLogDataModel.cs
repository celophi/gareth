namespace Gareth.Infrastructure.Providers.RequestLog;

internal sealed record RequestLogDataModel
{
    public DateTimeOffset At { get; init; }

    public string Method { get; init; } = string.Empty;

    public string Path { get; init; } = string.Empty;

    public int StatusCode { get; init; }

    public TimeSpan Duration { get; init; }

    public string? PlayerId { get; init; }

    public string? Body { get; init; }

    public string? ClientAddress { get; init; }
}
