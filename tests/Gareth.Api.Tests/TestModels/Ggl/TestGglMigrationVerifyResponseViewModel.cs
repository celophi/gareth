using System.Text.Json.Serialization;

namespace Gareth.Api.Tests.TestModels.Ggl;

public sealed record TestGglMigrationVerifyResponseViewModel
{
    [JsonPropertyName("migration_token")]
    public required string MigrationToken { get; init; }

    [JsonPropertyName("src_uuid")]
    public required string SrcUuid { get; init; }

    [JsonPropertyName("src_x_uid")]
    public required string SrcXUid { get; init; }

    [JsonPropertyName("balance_free_gem")]
    public required long BalanceFreeGem { get; init; }

    public required string Result { get; init; }

    public required int Code { get; init; }

    public required string Message { get; init; }

    [JsonPropertyName("balance_charge_gem")]
    public required long BalanceChargeGem { get; init; }

    [JsonPropertyName("balance_total_gem")]
    public required long BalanceTotalGem { get; init; }
}
