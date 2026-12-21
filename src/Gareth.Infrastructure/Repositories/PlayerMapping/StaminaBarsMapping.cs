using Gareth.Domain.Players;
using Gareth.Domain.Staminas;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class StaminaBarsMapping
{
    public static PlayerDataModel WithStaminaBars(this PlayerDataModel data, Player player) => data with
    {
        Stamina = ToData(player.StoredStamina),
        EventStamina = ToData(player.StoredEventStamina),
    };

    public static StaminaBars StaminaBarsOf(PlayerDataModel data) => new(GaugeOf(data.Stamina), GaugeOf(data.EventStamina));

    private static StaminaDataModel? ToData(StaminaGauge? gauge) => gauge is null
        ? null
        : new StaminaDataModel
        {
            Quantity = gauge.Quantity,
            LastUpdatedAt = gauge.LastUpdatedAt.ToUnixTimeSeconds(),
            RecoveryCountByGem = gauge.RecoveryCountByGem,
            RecoveryCountByItem = gauge.RecoveryCountByItem,
            LastRecoveredAt = gauge.LastRecoveredAt?.ToUnixTimeSeconds(),
        };

    private static StaminaGauge? GaugeOf(StaminaDataModel? stamina) => stamina is null
        ? null
        : new StaminaGauge(
            stamina.Quantity,
            UnixTime.From(stamina.LastUpdatedAt),
            stamina.RecoveryCountByGem,
            stamina.RecoveryCountByItem,
            UnixTime.FromOrNull(stamina.LastRecoveredAt));
}
