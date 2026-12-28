namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestRequestLogEntry
{
    public required DateTimeOffset At { get; init; }

    public required string Method { get; init; }

    public required string Path { get; init; }

    public required int StatusCode { get; init; }

    public required double DurationMilliseconds { get; init; }

    public required string? PlayerId { get; init; }

    public required string? Body { get; init; }

    public required string? ClientAddress { get; init; }
}
