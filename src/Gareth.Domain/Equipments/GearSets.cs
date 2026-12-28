using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Equipments;

public sealed record GearSets(long ArmorSeriesId, long AccessorySeriesId)
{
    private const int FirstArmorType = 1;
    private const int FirstAccessoryType = 4;
    private const int PiecesPerSet = 3;

    public bool HasArmorSet => ArmorSeriesId != 0;

    public bool HasAccessorySet => AccessorySeriesId != 0;

    public static GearSets Of(IEnumerable<EquipmentRecord> worn, IMasterDataProvider masterDataProvider)
    {
        var seriesByType = worn
            .Select(equipment => masterDataProvider.FindEquipment(equipment.MasterEquipmentId))
            .OfType<EquipmentMasterInfo>()
            .GroupBy(piece => piece.EquipmentType)
            .ToDictionary(group => group.Key, group => group.Last().MasterEquipmentSeriesId);

        return new(SeriesOf(seriesByType, FirstArmorType), SeriesOf(seriesByType, FirstAccessoryType));
    }

    public bool Has(long masterEquipmentSeriesId) =>
        masterEquipmentSeriesId != 0 && (ArmorSeriesId == masterEquipmentSeriesId || AccessorySeriesId == masterEquipmentSeriesId);

    private static long SeriesOf(IReadOnlyDictionary<int, long> seriesByType, int firstType)
    {
        var series = Enumerable.Range(firstType, PiecesPerSet).Select(type => seriesByType.GetValueOrDefault(type)).Distinct().ToList();

        return series is [var only] ? only : 0;
    }
}
