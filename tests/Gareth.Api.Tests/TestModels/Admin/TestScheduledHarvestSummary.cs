namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestScheduledHarvestSummary
{
    public required long MasterLotteryShopId { get; init; }

    public required string Name { get; init; }

    public required DateTimeOffset OpenAt { get; init; }

    public required DateTimeOffset? CloseAt { get; init; }

    public required bool IsOpen { get; init; }

    public required bool CanOpen { get; init; }
}
