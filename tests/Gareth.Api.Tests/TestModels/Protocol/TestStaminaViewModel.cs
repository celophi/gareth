namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestStaminaViewModel
{
    public int Quantity { get; init; }

    public int MaxQuantity { get; init; }

    public long LastUpdatedTime { get; init; }

    public int RecoveryCountByGem { get; init; }

    public int RecoveryCountByItem { get; init; }

    public long LastStaminaRecoveredAt { get; init; }
}
