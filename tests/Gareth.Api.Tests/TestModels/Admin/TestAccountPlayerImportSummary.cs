namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestAccountPlayerImportSummary
{
    public required long UserId { get; init; }

    public required string? Name { get; init; }
}
