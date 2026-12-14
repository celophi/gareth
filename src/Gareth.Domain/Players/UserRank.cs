namespace Gareth.Domain.Players;

public sealed record UserRank(long Exp, int Level)
{
    public static readonly UserRank Starting = new(0, 1);
}
