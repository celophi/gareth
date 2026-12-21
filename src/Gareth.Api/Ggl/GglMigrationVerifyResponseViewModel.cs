namespace Gareth.Api.Ggl;

public sealed record GglMigrationVerifyResponseViewModel(string MigrationToken, string SrcUuid, string SrcXUid, long BalanceFreeGem)
{
    public string Result { get; init; } = "OK";

    public int Code { get; init; }

    public string Message { get; init; } = string.Empty;

    public long BalanceChargeGem { get; init; }

    public long BalanceTotalGem { get; init; } = BalanceFreeGem;
}
