namespace Gareth.Domain.Providers.MasterData;

public sealed record WeaponMasterInfo(long MasterWeaponId, int WeaponType, long MasterIdentityId, int CustomWeaponType)
{
    public const int AllRarityCustomWeaponType = 1;

    public bool IsCustom => CustomWeaponType == AllRarityCustomWeaponType;
}
