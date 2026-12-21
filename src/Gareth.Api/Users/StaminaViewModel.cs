using Gareth.Api.Protocol;
using Gareth.Domain.Staminas;

namespace Gareth.Api.Users;

public sealed record StaminaViewModel(
    int Quantity,
    int MaxQuantity,
    GameTime LastUpdatedTime,
    int RecoveryCountByGem,
    int RecoveryCountByItem,
    GameTime LastStaminaRecoveredAt)
{
    public static StaminaViewModel From(Stamina stamina) =>
        new(
            stamina.Quantity,
            stamina.MaxQuantity,
            GameTime.Of(stamina.LastUpdatedAt),
            stamina.RecoveryCountByGem,
            stamina.RecoveryCountByItem,
            GameTime.Of(stamina.LastRecoveredAt));
}
