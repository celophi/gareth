namespace Gareth.Domain.Providers.MasterData;

public sealed record CombatStats(int Hp, int Mp, int PhyAtk, int PhyDef, int MagAtk, int MagDef, int Luck)
{
    public static CombatStats Zero { get; } = new(0, 0, 0, 0, 0, 0, 0);
}
