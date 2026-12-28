using Gareth.Domain.Characters;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyList<PlayerWeapon> KeptWeapons => _roster.KeptWeapons;

    public IReadOnlyList<PlayerWeapon> Weapons => _roster.Weapons(Profile.Gender, RegisteredAt);

    public IReadOnlyList<WeaponLevel> StoredWeaponLevels => _weaponLevelBook.Stored;

    public IReadOnlyList<WeaponLevel> WeaponLevels(IMasterDataProvider masterDataProvider) =>
        _weaponLevelBook.All(Weapons.Select(weapon => masterDataProvider.WeaponTypeOf(weapon.MasterWeaponId)).Union(masterDataProvider.WeaponTypes()));

    public OwnedWeapons OwnedWeaponsOf(IMasterDataProvider masterDataProvider) => new(Weapons, WeaponLevels(masterDataProvider));

    private IReadOnlyList<PlayerWeapon> KeepWeapons(IEnumerable<long> masterWeaponIds, DateTimeOffset now) =>
        _roster.KeepWeapons(masterWeaponIds, now, Profile.Gender, RegisteredAt);
}
