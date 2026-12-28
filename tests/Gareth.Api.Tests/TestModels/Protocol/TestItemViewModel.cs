namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestItemViewModel
{
    public required long MasterItemId { get; init; }

    public required int Quantity { get; init; }
}
