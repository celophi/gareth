using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestBalanceEntryViewModel
{
    [JsonPropertyName("balance_charge_gem")]
    public long BalanceChargeGem { get; init; }

    [JsonPropertyName("balance_free_gem")]
    public long BalanceFreeGem { get; init; }

    [JsonPropertyName("balance_total_gem")]
    public long BalanceTotalGem { get; init; }
}
