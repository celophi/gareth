namespace Gareth.Api.Characters;

public sealed record CharacterSetsCharacterViewModel(
    string? CharacterId,
    long? MasterWeaponId,
    IReadOnlyList<long>? MasterCharacterStrategyIds,
    bool? IsLocked);
