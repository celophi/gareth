namespace Gareth.Domain.Providers.MasterData;

public sealed record BoostItemMasterInfo(long MasterBoostItemId, BoostType BoostType, int Ratio)
{
    public const int FullRatio = 10_000;
}
