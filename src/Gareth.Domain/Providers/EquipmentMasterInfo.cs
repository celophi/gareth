namespace Gareth.Domain.Providers;

public sealed record EquipmentMasterInfo(long MasterEquipmentId, int EquipmentType)
{
    public long MasterEquipmentSeriesId { get; init; }
}
