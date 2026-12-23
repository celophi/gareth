using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Inventories;

public sealed record GemSpendPage(int Offset, int Limit, IReadOnlyList<GemSpend> Spends, bool HasNext)
{
    public const int DefaultLimit = 20;

    public static GemSpendPage Of(IEnumerable<GemSpend> spends, DateTimeOffset now, int? offset, int? limit)
    {
        var start = offset ?? 0;
        var size = limit ?? DefaultLimit;
        if (start < 0 || size <= 0)
        {
            throw new GameException(GameErrorType.PaymentHistoryPageInvalid, $"Offset {start} and limit {size} make no page.");
        }

        var oldest = Wallet.OldestGemSpendKeptAt(now);
        var recent = spends
            .Where(spend => spend.SpentAt >= oldest)
            .OrderByDescending(spend => spend.SpentAt)
            .ToArray();

        return new GemSpendPage(start, size, [.. recent.Skip(start).Take(size)], recent.Length > (long)start + size);
    }
}
