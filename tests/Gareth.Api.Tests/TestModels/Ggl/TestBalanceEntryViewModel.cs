using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestBalanceEntryViewModel
{
    [JsonPropertyName("balance_charge_gem")]
    public required long BalanceChargeGem { get; init; }

    [JsonPropertyName("balance_free_gem")]
    public required long BalanceFreeGem { get; init; }

    [JsonPropertyName("balance_total_gem")]
    public required long BalanceTotalGem { get; init; }
}
