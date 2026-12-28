using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestTransactionViewModel
{
    [JsonPropertyName("transaction_type")]
    public required string TransactionType { get; init; }

    public required string Date { get; init; }

    public required string Reason { get; init; }

    [JsonPropertyName("balance_change_charge")]
    public required string BalanceChangeCharge { get; init; }

    [JsonPropertyName("balance_change_free")]
    public required string BalanceChangeFree { get; init; }
}
