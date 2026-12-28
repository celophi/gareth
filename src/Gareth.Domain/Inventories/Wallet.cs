using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Inventories;

public sealed class Wallet(int gems, IEnumerable<Balance> items, IEnumerable<Balance> points, IEnumerable<GemSpend> gemSpends)
{
    public const int GemLimit = 999_999_999;

    public const int GemSpendHistoryLimit = 1_000;

    public const int GemSpendHistoryMonths = 3;

    private readonly List<GemSpend> _gemSpends = [.. gemSpends];

    public static Wallet Empty => new(0, [], [], []);

    public int Gems { get; private set; } = gems;

    public IReadOnlyList<GemSpend> GemSpends => _gemSpends.AsReadOnly();

    public Balances Items { get; } = new(items, Balances.ItemLimit);

    public Balances Points { get; } = new(points, Balances.PointLimit);

    public bool IsWithinLimits => Gems is >= 0 and <= GemLimit && Items.IsWithinLimit && Points.IsWithinLimit;

    public Balance Lucre => Points.Of(Balances.LucrePointId);

    public static DateTimeOffset OldestGemSpendKeptAt(DateTimeOffset now) => now.AddMonths(-GemSpendHistoryMonths);

    internal bool EditGems(BalanceEdit edit)
    {
        var isChanged = edit.Changes(Gems, GemLimit, GameErrorType.AccountBalanceInvalid);
        Gems = edit.Amount;

        return isChanged;
    }

    internal bool EditLucre(BalanceEdit edit) =>
        Points.Edit(Balances.LucrePointId, edit, Balances.PointLimit, GameErrorType.AccountBalanceInvalid);

    internal bool EditSpellShards(BalanceEdit edit) =>
        Points.Edit(Balances.SpellShardPointId, edit, Balances.PointLimit, GameErrorType.AccountBalanceInvalid);

    internal bool EditEventPoint(long masterPointId, BalanceEdit edit) =>
        Points.Edit(masterPointId, edit, Balances.PointLimit, GameErrorType.EventPointBalanceInvalid);

    internal bool EditItem(long masterItemId, BalanceEdit edit, int maxLimit, GameErrorType invalid) =>
        Items.Edit(masterItemId, edit, maxLimit, invalid);

    internal int SpendGems(int cost, string reason, string details, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cost);

        if (cost > Gems)
        {
            throw new GameException(GameErrorType.GemsInsufficient, $"{details} costs {cost} gems; the player has {Gems}.");
        }

        Gems -= cost;

        if (cost > 0)
        {
            _gemSpends.Insert(0, new GemSpend(cost, reason, now));
            var oldest = OldestGemSpendKeptAt(now);
            _gemSpends.RemoveAll(spend => spend.SpentAt < oldest);
            if (_gemSpends.Count > GemSpendHistoryLimit)
            {
                _gemSpends.RemoveRange(GemSpendHistoryLimit, _gemSpends.Count - GemSpendHistoryLimit);
            }
        }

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
