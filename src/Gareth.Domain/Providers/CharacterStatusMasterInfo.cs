namespace Gareth.Domain.Providers;

public sealed record CharacterStatusMasterInfo(
    long MasterCharacterStatusId,
    CombatStats Min,
    CombatStats Max,
    CombatStats LimitbreakMax);
