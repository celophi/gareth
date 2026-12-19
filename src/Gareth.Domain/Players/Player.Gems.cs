using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const int GemLimit = 999_999_999;

    private int SpendGems(int cost, string purpose)
    {
        if (cost > Gems)
        {
            throw new GameException(GameErrorType.GemsInsufficient, $"{purpose} costs {cost} gems; the player has {Gems}.");
        }

        Gems -= cost;

        return Gems;
    }
}
