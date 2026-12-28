namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestAccountSummary
{
    public required long? UserId { get; init; }

    public required string XUid { get; init; }

    public required string Uuid { get; init; }

    public required string? Name { get; init; }

    public required DateTimeOffset RegisteredAt { get; init; }
}
