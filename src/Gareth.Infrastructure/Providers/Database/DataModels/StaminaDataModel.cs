namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record StaminaDataModel
{
    public int Quantity { get; init; }

    public long LastUpdatedAt { get; init; }

    public int RecoveryCountByGem { get; init; }

    public int RecoveryCountByItem { get; init; }

    public long? LastRecoveredAt { get; init; }
}
