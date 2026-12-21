namespace Gareth.Domain.Characters;

public sealed record BondGrowth(
    IReadOnlyList<LinkLevel> LinkLevels,
    IReadOnlyList<long> LeveledUpIdentityIds,
    IReadOnlyList<WeaponLevel> WeaponLevels,
    int WeaponExp)
{
    public static BondGrowth None { get; } = new([], [], [], 0);
}
