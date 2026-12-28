namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestStaminaViewModel
{
    public required int Quantity { get; init; }

    public required int MaxQuantity { get; init; }

    public required long LastUpdatedTime { get; init; }

    public required int RecoveryCountByGem { get; init; }

    public required int RecoveryCountByItem { get; init; }

    public required long LastStaminaRecoveredAt { get; init; }
}
