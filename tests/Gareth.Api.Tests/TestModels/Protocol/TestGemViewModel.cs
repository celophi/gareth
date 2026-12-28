namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestGemViewModel
{
    public required int ChargeAmount { get; init; }

    public required int FreeAmount { get; init; }
}
