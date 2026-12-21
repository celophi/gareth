namespace Gareth.Domain.Characters;

public sealed record CharacterChange(string CharacterId, long? MasterWeaponId, IReadOnlyList<long>? StrategyIds, bool? IsLocked);
