namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestRequestLogEntry
{
    public DateTimeOffset At { get; init; }

    public string Method { get; init; } = default!;

    public string Path { get; init; } = default!;

    public int StatusCode { get; init; }

    public double DurationMilliseconds { get; init; }

    public string? PlayerId { get; init; }
}
