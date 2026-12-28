namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestAccountBalanceSummary
{
    public required long UserId { get; init; }

    public required string? Name { get; init; }

    public required int Lucre { get; init; }

    public required int FreeCrystals { get; init; }

    public required int SpellShards { get; init; }

    public required int LoginDays { get; init; }

    public required IReadOnlyList<TestEventPointSummary> EventPoints { get; init; }

    public required long PlayerVersion { get; init; }

    public required IReadOnlyList<TestTraderPointSummary> TraderPoints { get; init; }

    public required IReadOnlyList<TestInventoryItemSummary> InventoryItems { get; init; }
}
