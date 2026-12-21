using Gareth.Domain.Staminas;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record StaminaStructViewModel(
    int Quantity,
    int MaxQuantity,
    GameTime LastUpdatedTime,
    int RecoveryCountByGem,
    int RecoveryCountByItem,
    GameTime LastStaminaRecoveredAt)
{
    public static StaminaStructViewModel From(Stamina stamina) =>
        new(
            stamina.Quantity,
            stamina.MaxQuantity,
            GameTime.Of(stamina.LastUpdatedAt),
            stamina.RecoveryCountByGem,
            stamina.RecoveryCountByItem,
            GameTime.Of(stamina.LastRecoveredAt));
}
