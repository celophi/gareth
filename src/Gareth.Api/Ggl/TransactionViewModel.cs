using System.Globalization;
using Gareth.Domain.Inventories;

namespace Gareth.Api.Ggl;

// The Unity client only reads the balance changes when these JSON values are strings.
public sealed record TransactionViewModel(
    int TransactionType,
    string Date,
    string Reason,
    string BalanceChangeCharge,
    string BalanceChangeFree)
{
    public static TransactionViewModel From(GemSpend spend) => new(
        1,
        spend.SpentAt.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
        spend.Purpose,
        "0",
        spend.Amount.ToString(CultureInfo.InvariantCulture));
}
