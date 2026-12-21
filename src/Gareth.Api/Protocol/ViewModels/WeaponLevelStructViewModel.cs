using Gareth.Domain.Characters;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record WeaponLevelStructViewModel(int WeaponType, int Exp, int Level)
{
    public static WeaponLevelStructViewModel From(WeaponLevel level) => new(level.WeaponType, level.Exp, level.Level);
}
