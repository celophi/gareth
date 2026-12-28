using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestRefundBalanceEntryViewModel
{
    [JsonPropertyName("balance_charge_gem")]
    public required long BalanceChargeGem { get; init; }

    [JsonPropertyName("balance_free_gem")]
    public required long BalanceFreeGem { get; init; }

    [JsonPropertyName("balance_total_gem")]
    public required long BalanceTotalGem { get; init; }

    [JsonPropertyName("payback_code")]
    public required string PaybackCode { get; init; }
}
