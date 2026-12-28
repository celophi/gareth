namespace Gareth.Domain.Providers.MasterData;

public sealed record MemoryGemMasterInfo(
    long MasterMemoryGemId,
    int Rarity,
    int MasterMemoryGemLevelGroupId,
    int MemoryGemType,
    long LimitbreakTargetMemoryGemId,
    long LimitbreakMaterialMemoryGemId)
{
    public const int MaterialMemoryGemType = 1;

    public long MasterMemoryGemStatusId { get; init; }

    public bool IsMaterial => MemoryGemType == MaterialMemoryGemType;

    public bool CanEat(MemoryGemMasterInfo material) =>
        LimitbreakMaterialMemoryGemId != 0
            ? material.MasterMemoryGemId == LimitbreakMaterialMemoryGemId
            : material.MasterMemoryGemId == MasterMemoryGemId
                || (material.IsMaterial && material.LimitbreakTargetMemoryGemId == 0 && material.Rarity == Rarity);
}
