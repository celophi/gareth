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
    private const string UseTransactionType = "1";

    private const string NoPaidCrystals = "0";

    public static TransactionViewModel From(GemSpend spend) => new(
        UseTransactionType,
        spend.SpentAt.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
        spend.Purpose,
        NoPaidCrystals,
        spend.Amount.ToString(CultureInfo.InvariantCulture));
}
