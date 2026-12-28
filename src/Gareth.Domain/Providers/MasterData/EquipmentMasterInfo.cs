namespace Gareth.Domain.Providers.MasterData;

public sealed record EquipmentMasterInfo(long MasterEquipmentId, int EquipmentType)
{
    public long MasterEquipmentSeriesId { get; init; }
}
