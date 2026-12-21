namespace Gareth.Domain.Rankings;

public sealed record RankingUnit(long MasterId, int Rarity, int Level)
{
    public static RankingUnit None { get; } = new(0, 0, 0);
}
