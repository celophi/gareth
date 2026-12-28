namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestTraderPointSummary
{
    public required long MasterLotteryPointItemId { get; init; }

    public required string Name { get; init; }

    public required int Quantity { get; init; }

    public required int MaxLimit { get; init; }

    public required bool IsOpen { get; init; }
}
