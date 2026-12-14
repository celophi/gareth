namespace Gareth.Api.Tests.TestModels;

public record TestAccountSummary
{
    public long? UserId { get; init; }

    public string XUid { get; init; } = default!;

    public string Uuid { get; init; } = default!;

    public string? Name { get; init; }

    public DateTimeOffset RegisteredAt { get; init; }
}
