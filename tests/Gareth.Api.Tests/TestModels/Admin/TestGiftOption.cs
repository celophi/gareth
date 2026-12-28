namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestGiftOption
{
    public required string Kind { get; init; }

    public required long ItemId { get; init; }

    public required string Name { get; init; }

    public required string Category { get; init; }

    public required int MostAtOnce { get; init; }
}
