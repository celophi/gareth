namespace Gareth.Api.Staminas;

public sealed record StaminaRecoveryRequestViewModel(int? StaminaRecoveryType, long? MasterItemId, int? Quantity, int? RecoveryCount);
