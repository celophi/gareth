namespace Gareth.Domain.Players;

public sealed record CharacterChange(string CharacterId, long? MasterWeaponId, IReadOnlyList<long>? StrategyIds, bool? IsLocked);
