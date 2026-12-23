using System.Globalization;
using Gareth.Domain.Inventories;

namespace Gareth.Api.Ggl;

public sealed record TransactionViewModel(
    string TransactionType,
    string Date,
    string Reason,
    string BalanceChangeCharge,
    string BalanceChangeFree)
{
    public static TransactionViewModel From(GemSpend spend) => new(
        "1",
        spend.SpentAt.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
        spend.Purpose,
        "0",
        spend.Amount.ToString(CultureInfo.InvariantCulture));
}
