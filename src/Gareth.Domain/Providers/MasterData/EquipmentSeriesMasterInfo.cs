namespace Gareth.Domain.Providers.MasterData;

public sealed record EquipmentSeriesMasterInfo(
    long MasterEquipmentSeriesId,
    int EfficacyTarget,
    int EfficacyType,
    int EfficacyValueType,
    int Value,
    long MasterEquipmentFilterId);
