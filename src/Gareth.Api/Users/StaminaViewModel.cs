using Gareth.Domain.Staminas;

namespace Gareth.Api.Users;

public sealed record StaminaViewModel(
    int Quantity,
    int MaxQuantity,
    long LastUpdatedTime,
    int RecoveryCountByGem,
    int RecoveryCountByItem,
    long LastStaminaRecoveredAt)
{
    public static StaminaViewModel From(Stamina stamina) =>
        new(
            stamina.Quantity,
            stamina.MaxQuantity,
            stamina.LastUpdatedAt.ToUnixTimeSeconds(),
            stamina.RecoveryCountByGem,
            stamina.RecoveryCountByItem,
            stamina.LastRecoveredAt?.ToUnixTimeSeconds() ?? 0);
}
