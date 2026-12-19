namespace Gareth.Domain.Providers;

public sealed record CharacterMasterInfo(
    long MasterCharacterId,
    int Rarity,
    long MasterWeaponId,
    int MasterCharacterLevelGroupId = 1,
    long MasterCharacterStatusWaterLimitId = 0,
    long MasterIdentityId = 0);
