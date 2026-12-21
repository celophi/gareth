using Gareth.Domain.Characters;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record WeaponStructViewModel(long MasterWeaponId, GameTime RegisteredAt)
{
    public static WeaponStructViewModel From(PlayerWeapon weapon) => new(weapon.MasterWeaponId, GameTime.Of(weapon.RegisteredAt));
}
