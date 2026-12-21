namespace Gareth.Domain.Staminas;

public sealed record StaminaRecovery(bool IsEvent, bool UsesGems, long MasterItemId, int Quantity);
