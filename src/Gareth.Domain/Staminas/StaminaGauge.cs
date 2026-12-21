using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Staminas;

public sealed record StaminaGauge(
    int Quantity,
    DateTimeOffset LastUpdatedAt,
    int RecoveryCountByGem = 0,
    int RecoveryCountByItem = 0,
    DateTimeOffset? LastRecoveredAt = null)
{
    public static StaminaGauge Full(int maxQuantity, DateTimeOffset at) => new(maxQuantity, at);

    public StaminaGauge SettledAt(DateTimeOffset now, int maxQuantity, int recoverySeconds, GameRegion region)
    {
        var gauge = LastRecoveredAt is { } recoveredAt && region.GameDateOf(recoveredAt) < region.GameDateOf(now)
            ? this with { RecoveryCountByGem = 0, RecoveryCountByItem = 0 }
            : this;

        if (gauge.Quantity >= maxQuantity || now < gauge.LastUpdatedAt)
        {
            return gauge with { LastUpdatedAt = now };
        }

        var recovered = (long)((now - gauge.LastUpdatedAt).TotalSeconds / recoverySeconds);

        return gauge.Quantity + recovered >= maxQuantity
            ? gauge with { Quantity = maxQuantity, LastUpdatedAt = now }
            : gauge with { Quantity = gauge.Quantity + (int)recovered, LastUpdatedAt = gauge.LastUpdatedAt.AddSeconds(recovered * recoverySeconds) };
    }

    public Stamina ToStamina(int maxQuantity) => new(Quantity, maxQuantity, LastUpdatedAt)
    {
        RecoveryCountByGem = RecoveryCountByGem,
        RecoveryCountByItem = RecoveryCountByItem,
        LastRecoveredAt = LastRecoveredAt,
    };
}
