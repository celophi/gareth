namespace Gareth.Domain.Characters;

public sealed record OwnedWeapons(IReadOnlyList<PlayerWeapon> Weapons, IReadOnlyList<WeaponLevel> Levels)
{
    public static OwnedWeapons None { get; } = new([], []);
}
