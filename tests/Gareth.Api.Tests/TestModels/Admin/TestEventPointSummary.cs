namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestEventPointSummary
{
    public required long MasterPointId { get; init; }

    public required string Name { get; init; }

    public required int Quantity { get; init; }

    public required int MaxLimit { get; init; }

    public required bool IsOpen { get; init; }
}
