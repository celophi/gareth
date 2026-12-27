using Gareth.Domain.Staminas;

namespace Gareth.Api.Staminas;

public sealed record StaminaRecoveryRequestViewModel(int? StaminaRecoveryType, long? MasterItemId, int? Quantity, int? RecoveryCount)
{
    private const int GemRecoveryType = 1;

    public StaminaRecovery ToRecovery(bool isEvent) =>
        new(isEvent, StaminaRecoveryType == GemRecoveryType, MasterItemId ?? 0, Quantity ?? 0);
}
