using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Inventories;

public sealed class Wallet(int gems, IEnumerable<Balance> items, IEnumerable<Balance> points)
{
    public const int GemLimit = 999_999_999;

    public static Wallet Empty => new(0, [], []);

    public int Gems { get; private set; } = gems;

    public Balances Items { get; } = new(items, Balances.ItemLimit);

    public Balances Points { get; } = new(points, Balances.PointLimit);

    public Balance Lucre => Points.Of(Balances.LucrePointId);

    internal int SpendGems(int cost, string purpose)
    {
        if (cost > Gems)
        {
            throw new GameException(GameErrorType.GemsInsufficient, $"{purpose} costs {cost} gems; the player has {Gems}.");
        }

        Gems -= cost;

        return Gems;
    }

    internal int ReceiveGems(int gems)
    {
        Gems = (int)Math.Min((long)Gems + gems, GemLimit);

        return Gems;
    }

    internal void SpendItems(IEnumerable<Balance> items, string? details = null)
    {
        if (!Items.TrySpend(items))
        {
            throw new GameException(GameErrorType.ItemsInsufficient, details);
        }
    }

    internal Balance SpendPoint(Balance point, string? details = null)
    {
        if (!Points.TrySpend([point]))
        {
            throw new GameException(
                point.MasterId == Balances.LucrePointId ? GameErrorType.LucreInsufficient : GameErrorType.PointsInsufficient,
                details);
        }

        return Points.Of(point.MasterId);
    }

    internal void Pay(IReadOnlyCollection<Balance> items, int lucre)
    {
        if (!Items.Covers(items))
        {
            throw new GameException(GameErrorType.ItemsInsufficient);
        }

        if (!Points.Covers([new Balance(Balances.LucrePointId, lucre)]))
        {
            throw new GameException(GameErrorType.LucreInsufficient);
        }

        _ = Items.TrySpend(items);
        _ = Points.TrySpend([new Balance(Balances.LucrePointId, lucre)]);
    }

    internal IReadOnlyList<Balance> ReceiveItems(IEnumerable<Balance> items) => Items.Receive(items);

    internal IReadOnlyList<Balance> ReceivePoints(IEnumerable<Balance> points) => Points.Receive(points);

    internal IReadOnlyList<Balance> UseItems(IEnumerable<Balance> items) => Items.Use(items);
}
