using Gareth.Domain.Characters;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyList<PlayerWeapon> KeptWeapons => _roster.KeptWeapons;

    public IReadOnlyList<PlayerWeapon> Weapons => _roster.Weapons(Profile.Gender, RegisteredAt);

    public IReadOnlyList<WeaponLevel> WeaponLevels(IMasterDataProvider masterDataProvider) =>
        [.. Weapons.Select(weapon => masterDataProvider.WeaponTypeOf(weapon.MasterWeaponId))
            .Union(masterDataProvider.WeaponTypes())
            .Order()
            .Select(weaponType => new WeaponLevel(weaponType, 0, 1))];

    public CharacterSet SetCharacters(IReadOnlyList<CharacterChange> changes, IMasterDataProvider masterDataProvider) =>
        new([.. _roster.SetCharacters(changes, Profile.Gender, RegisteredAt, masterDataProvider).Select(CharacterOf).Select(ViewOf)]);

    private IReadOnlyList<PlayerWeapon> KeepWeapons(IEnumerable<long> masterWeaponIds, DateTimeOffset now) =>
        _roster.KeepWeapons(masterWeaponIds, now, Profile.Gender, RegisteredAt);
}
