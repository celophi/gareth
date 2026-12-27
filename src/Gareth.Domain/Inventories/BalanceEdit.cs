using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Inventories;

public sealed record BalanceEdit(int Expected, int Amount)
{
    internal bool Changes(int current, int limit, GameErrorType invalid)
    {
        if (Expected < 0 || Expected > limit || Amount < 0 || Amount > limit)
        {
            throw new GameException(invalid);
        }

        if (current != Expected)
        {
            throw new GameException(GameErrorType.AccountBalanceChanged);
        }

        return current != Amount;
    }
}
