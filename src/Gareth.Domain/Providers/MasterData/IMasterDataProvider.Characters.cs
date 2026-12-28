namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    CharacterMasterInfo GetCharacter(long masterCharacterId);

    WeaponMasterInfo? FindWeapon(long masterWeaponId);

    int CharacterSellPriceOf(int rarity);

    IReadOnlyList<SellItemLotteryMasterInfo> SellItemLotteryOf(long masterSellItemLotteryGroupId);

    IReadOnlyList<int> CharacterLevelExpOf(int masterCharacterLevelGroupId);

    int CharacterExpItemValueOf(long masterItemId);

    StatusWaterItemMasterInfo? FindStatusWaterItem(long masterItemId);

    IReadOnlyList<int> StatusWaterLimitOf(long masterCharacterStatusWaterLimitId);

    int WeaponTypeOf(long masterWeaponId);

    IEnumerable<int> WeaponTypes();

    IReadOnlyList<LinkLevelMasterInfo> LinkLevelsOf(long masterIdentityId);

    IReadOnlyList<WeaponLevelMasterInfo> WeaponLevelsOf(int weaponType);
}
