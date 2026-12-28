namespace Gareth.Domain.Providers.MasterData;

public sealed record CharacterStatusMasterInfo(
    long MasterCharacterStatusId,
    CombatStats Min,
    CombatStats Max,
    CombatStats LimitbreakMax);
