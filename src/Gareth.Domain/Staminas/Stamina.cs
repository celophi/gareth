namespace Gareth.Domain.Staminas;

public sealed record Stamina(int Quantity, int MaxQuantity, DateTimeOffset LastUpdatedAt)
{
    public int RecoveryCountByGem { get; init; }

    public int RecoveryCountByItem { get; init; }

    public DateTimeOffset? LastRecoveredAt { get; init; }
}
