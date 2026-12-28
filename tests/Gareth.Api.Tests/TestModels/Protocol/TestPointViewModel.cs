namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestPointViewModel
{
    public required long MasterPointId { get; init; }

    public required int Quantity { get; init; }
}
