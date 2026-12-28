using System.Text.Json;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, List<LotteryEquipmentMasterInfo>> lotteryEquipments = Load("MasterLotteryEquipment.json", ReadLotteryEquipments, options.Directory);
    private readonly Dictionary<long, List<EquipmentMasterInfo>> equipments = LoadEquipments(options.Directory);
    private readonly Dictionary<long, EquipmentMasterInfo> equipmentById = Load("MasterEquipment.json", ReadEquipmentsById, options.Directory);
    private readonly Dictionary<long, EquipmentSeriesMasterInfo> equipmentSeries = Load("MasterEquipmentSeries.json", ReadEquipmentSeries, options.Directory);
    private readonly Dictionary<int, List<EquipmentMainOptionMasterInfo>> equipmentMainOptions = Load("MasterEquipmentMainOption.json", ReadEquipmentMainOptions, options.Directory);
    private readonly Dictionary<int, List<EquipmentSubOptionMasterInfo>> equipmentSubOptions = Load("MasterEquipmentSubOption.json", ReadEquipmentSubOptions, options.Directory);
    private readonly Dictionary<int, List<EquipmentSubOptionRateMasterInfo>> equipmentSubOptionRates = Load("MasterEquipmentSubOptionRate.json", ReadEquipmentSubOptionRates, options.Directory);
    private readonly Dictionary<int, EquipmentLevelMasterInfo> equipmentLevels = Load("MasterEquipmentLevel.json", ReadEquipmentLevels, options.Directory);
    private readonly Dictionary<long, EquipmentExpItemMasterInfo> equipmentExpItems = Load("MasterEquipmentExpItem.json", ReadEquipmentExpItems, options.Directory);
    private readonly Dictionary<int, EquipmentSellPriceMasterInfo> equipmentSellPrices = Load("MasterEquipmentSellPrice.json", ReadEquipmentSellPrices, options.Directory);
    private readonly Dictionary<long, int> equipmentResetGroups = Load("MasterEquipment.json", ReadEquipmentResetGroups, options.Directory);
    private readonly Dictionary<(int GroupId, int Rarity), EquipmentResetMasterInfo> equipmentResets = Load("MasterEquipmentReset.json", ReadEquipmentResets, options.Directory);
    private readonly Dictionary<long, FixedEquipmentRow> fixedEquipmentRows = Load("MasterFixedEquipment.json", ReadFixedEquipmentRows, options.Directory);
    private readonly Dictionary<long, List<FixedEquipmentSubOptionMasterInfo>> fixedEquipmentSubOptions = Load(
        "MasterFixedEquipmentSubOption.json", ReadFixedEquipmentSubOptions, options.Directory);

    public IReadOnlyList<LotteryEquipmentMasterInfo> LotteryEquipmentsOf(long masterLotteryEquipmentGroupId) =>
        lotteryEquipments.TryGetValue(masterLotteryEquipmentGroupId, out var rows) ? rows : [];

    public IReadOnlyList<EquipmentMasterInfo> EquipmentsOf(long masterLotteryEquipmentSeriesGroupId) =>
        equipments.TryGetValue(masterLotteryEquipmentSeriesGroupId, out var rows) ? rows : [];

    public EquipmentMasterInfo? FindEquipment(long masterEquipmentId) => equipmentById.GetValueOrDefault(masterEquipmentId);

    public EquipmentSeriesMasterInfo? FindEquipmentSeries(long masterEquipmentSeriesId) =>
        equipmentSeries.GetValueOrDefault(masterEquipmentSeriesId);

    public IReadOnlyList<EquipmentMainOptionMasterInfo> EquipmentMainOptionsOf(int equipmentType) =>
        equipmentMainOptions.TryGetValue(equipmentType, out var rows) ? rows : [];

    public IReadOnlyList<EquipmentSubOptionMasterInfo> EquipmentSubOptionsOf(int rarity) =>
        equipmentSubOptions.TryGetValue(rarity, out var rows) ? rows : [];

    public IReadOnlyList<EquipmentSubOptionRateMasterInfo> EquipmentSubOptionRatesOf(int rarity) =>
        equipmentSubOptionRates.TryGetValue(rarity, out var rows) ? rows : [];

    public EquipmentMainOptionMasterInfo? FindEquipmentMainOption(long masterEquipmentMainOptionId) =>
        equipmentMainOptions.Values.SelectMany(rows => rows)
            .FirstOrDefault(row => row.MasterEquipmentMainOptionId == masterEquipmentMainOptionId);

    public IReadOnlyList<EquipmentLevelMasterInfo> EquipmentLevels => [.. equipmentLevels.Values];

    public IReadOnlyList<EquipmentExpItemMasterInfo> EquipmentExpItems => [.. equipmentExpItems.Values];

    public EquipmentSellPriceMasterInfo? FindEquipmentSellPrice(int rarity) => equipmentSellPrices.GetValueOrDefault(rarity);

    public EquipmentResetMasterInfo? FindEquipmentReset(long masterEquipmentId, int rarity) =>
        equipmentResetGroups.TryGetValue(masterEquipmentId, out var groupId) ? equipmentResets.GetValueOrDefault((groupId, rarity)) : null;

    public FixedEquipmentMasterInfo? FindFixedEquipment(long masterFixedEquipmentId) =>
        fixedEquipmentRows.TryGetValue(masterFixedEquipmentId, out var row)
            ? new FixedEquipmentMasterInfo(
                row.MasterFixedEquipmentId,
                row.MasterEquipmentId,
                row.Rarity,
                row.Level,
                row.MasterEquipmentMainOptionId,
                fixedEquipmentSubOptions.TryGetValue(masterFixedEquipmentId, out var subOptions) ? subOptions : [])
            : null;

    private static Dictionary<long, FixedEquipmentRow> ReadFixedEquipmentRows(Stream stream) =>
        JsonSerializer.Deserialize<List<FixedEquipmentRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterFixedEquipmentId);

    private static Dictionary<long, List<FixedEquipmentSubOptionMasterInfo>> ReadFixedEquipmentSubOptions(Stream stream) =>
        JsonSerializer.Deserialize<List<FixedEquipmentSubOptionRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterFixedEquipmentId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderBy(row => row.MasterFixedEquipmentSubOptionId)
                    .Select(row => new FixedEquipmentSubOptionMasterInfo(row.MasterEquipmentSubOptionId, row.Value, row.ValueUpCount))
                    .ToList());

    private static Dictionary<long, List<LotteryEquipmentMasterInfo>> ReadLotteryEquipments(Stream stream) =>
        JsonSerializer.Deserialize<List<LotteryEquipmentRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterLotteryEquipmentGroupId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new LotteryEquipmentMasterInfo(
                    row.MasterLotteryEquipmentId,
                    row.Group,
                    row.LotteryEquipmentType,
                    row.MasterLotteryEquipmentSeriesGroupId,
                    row.Rarity,
                    row.AllowedTypes,
                    row.MasterRewardId,
                    row.Rate)).ToList());

    private static Dictionary<long, List<EquipmentMasterInfo>> LoadEquipments(string directory)
    {
        var bySeries = Load("MasterEquipment.json", ReadEquipmentsBySeries, directory);
        var seriesGroups = Load("MasterLotteryEquipmentSeries.json", ReadLotteryEquipmentSeries, directory);

        return seriesGroups.ToDictionary(
            group => group.Key,
            group => group.Value.SelectMany(series => bySeries.GetValueOrDefault(series, [])).ToList());
    }

    private static Dictionary<long, List<EquipmentMasterInfo>> ReadEquipmentsBySeries(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterEquipmentSeriesId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(EquipmentInfoOf).ToList());

    private static Dictionary<long, EquipmentMasterInfo> ReadEquipmentsById(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterEquipmentId, EquipmentInfoOf);

    private static EquipmentMasterInfo EquipmentInfoOf(EquipmentRow row) =>
        new(row.MasterEquipmentId, row.EquipmentType) { MasterEquipmentSeriesId = row.MasterEquipmentSeriesId };

    private static Dictionary<long, EquipmentSeriesMasterInfo> ReadEquipmentSeries(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentSeriesRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterEquipmentSeriesId,
                row => new EquipmentSeriesMasterInfo(row.MasterEquipmentSeriesId, row.EfficacyTarget, row.EfficacyType,
                    row.EfficacyValueType, row.Value, row.MasterEquipmentFilterId));

    private static Dictionary<long, List<long>> ReadLotteryEquipmentSeries(Stream stream) =>
        JsonSerializer.Deserialize<List<LotteryEquipmentSeriesRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterLotteryEquipmentSeriesGroupId)
            .ToDictionary(group => group.Key, group => group.Select(row => row.MasterEquipmentSeriesId).ToList());

    private static Dictionary<int, List<EquipmentMainOptionMasterInfo>> ReadEquipmentMainOptions(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentMainOptionRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.EquipmentType)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new EquipmentMainOptionMasterInfo(
                    row.MasterEquipmentMainOptionId, row.EfficacyType, row.EfficacyValueType, row.EnableDuplicatedWithSubOption)
                {
                    MasterEquipmentMainOptionEffectGroupId = row.MasterEquipmentMainOptionEffectGroupId,
                    MainOptionStatusGroupId = row.MainOptionStatusGroupId,
                }).ToList());

    private static Dictionary<int, List<EquipmentSubOptionMasterInfo>> ReadEquipmentSubOptions(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentSubOptionRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.Rarity)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new EquipmentSubOptionMasterInfo(
                    row.MasterEquipmentSubOptionId, row.EfficacyType, row.EfficacyValueType, row.MinValue, row.MaxValue)).ToList());

    private static Dictionary<int, List<EquipmentSubOptionRateMasterInfo>> ReadEquipmentSubOptionRates(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentSubOptionRateRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.Rarity)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new EquipmentSubOptionRateMasterInfo(row.OpenCount, row.Rate)).ToList());

    private static Dictionary<int, EquipmentLevelMasterInfo> ReadEquipmentLevels(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentLevelRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.Level, row => new EquipmentLevelMasterInfo(
                row.Level, row.RequiredExp, row.IsGrowSuboption != 0, row.Price, row.RefineCost));

    private static Dictionary<long, EquipmentExpItemMasterInfo> ReadEquipmentExpItems(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentExpItemRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterEquipmentExpItemId, row => new EquipmentExpItemMasterInfo(row.MasterEquipmentExpItemId, row.Value));

    private static Dictionary<int, EquipmentSellPriceMasterInfo> ReadEquipmentSellPrices(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentSellPriceRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.Rarity, row => new EquipmentSellPriceMasterInfo(row.Rarity, row.Price, row.BaseExp));

    private static Dictionary<long, int> ReadEquipmentResetGroups(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterEquipmentId, row => row.MasterEquipmentResetGroupId);

    private static Dictionary<(int GroupId, int Rarity), EquipmentResetMasterInfo> ReadEquipmentResets(Stream stream) =>
        JsonSerializer.Deserialize<List<EquipmentResetRow>>(stream, SerializationOptions)!
            .ToDictionary(row => (row.MasterEquipmentResetGroupId, row.Rarity), row => new EquipmentResetMasterInfo(row.RequiredItemAmount, row.RequiredLucreValue));

    private sealed record FixedEquipmentRow
    {
        public long MasterFixedEquipmentId { get; init; }

        public long MasterEquipmentId { get; init; }

        public int Rarity { get; init; }

        public int Level { get; init; }

        public long MasterEquipmentMainOptionId { get; init; }
    }

    private sealed record FixedEquipmentSubOptionRow
    {
        public long MasterFixedEquipmentSubOptionId { get; init; }

        public long MasterFixedEquipmentId { get; init; }

        public long MasterEquipmentSubOptionId { get; init; }

        public int ValueUpCount { get; init; }

        public int Value { get; init; }
    }

    private sealed record LotteryEquipmentRow
    {
        public long MasterLotteryEquipmentId { get; init; }

        public long MasterLotteryEquipmentGroupId { get; init; }

        public int Group { get; init; }

        public int LotteryEquipmentType { get; init; }

        public long MasterLotteryEquipmentSeriesGroupId { get; init; }

        public int Rarity { get; init; }

        public bool IsAll { get; init; }

        public bool IsHead { get; init; }

        public bool IsBody { get; init; }

        public bool IsArm { get; init; }

        public bool IsNecklace { get; init; }

        public bool IsRing { get; init; }

        public bool IsSpecial { get; init; }

        public long MasterRewardId { get; init; }

        public int Rate { get; init; }

        public EquipmentTypes AllowedTypes =>
            (IsAll ? EquipmentTypes.All : EquipmentTypes.None)
            | (IsHead ? EquipmentTypes.Head : EquipmentTypes.None)
            | (IsBody ? EquipmentTypes.Body : EquipmentTypes.None)
            | (IsArm ? EquipmentTypes.Arm : EquipmentTypes.None)
            | (IsNecklace ? EquipmentTypes.Necklace : EquipmentTypes.None)
            | (IsRing ? EquipmentTypes.Ring : EquipmentTypes.None)
            | (IsSpecial ? EquipmentTypes.Special : EquipmentTypes.None);
    }

    private sealed record EquipmentRow
    {
        public long MasterEquipmentId { get; init; }

        public long MasterEquipmentSeriesId { get; init; }

        public int EquipmentType { get; init; }

        public int MasterEquipmentResetGroupId { get; init; }
    }

    private sealed record EquipmentSeriesRow
    {
        public long MasterEquipmentSeriesId { get; init; }

        public int EfficacyTarget { get; init; }

        public int EfficacyType { get; init; }

        public int EfficacyValueType { get; init; }

        public int Value { get; init; }

        public long MasterEquipmentFilterId { get; init; }
    }

    private sealed record EquipmentResetRow
    {
        public int MasterEquipmentResetGroupId { get; init; }

        public int Rarity { get; init; }

        public int RequiredItemAmount { get; init; }

        public int RequiredLucreValue { get; init; }
    }

    private sealed record LotteryEquipmentSeriesRow
    {
        public long MasterLotteryEquipmentSeriesGroupId { get; init; }

        public long MasterEquipmentSeriesId { get; init; }
    }

    private sealed record EquipmentMainOptionRow
    {
        public long MasterEquipmentMainOptionId { get; init; }

        public int EquipmentType { get; init; }

        public int MasterEquipmentMainOptionEffectGroupId { get; init; }

        public int MainOptionStatusGroupId { get; init; }

        public int EfficacyType { get; init; }

        public int EfficacyValueType { get; init; }

        public bool EnableDuplicatedWithSubOption { get; init; }
    }

    private sealed record EquipmentSubOptionRow
    {
        public long MasterEquipmentSubOptionId { get; init; }

        public int Rarity { get; init; }

        public int EfficacyType { get; init; }

        public int EfficacyValueType { get; init; }

        public int MinValue { get; init; }

        public int MaxValue { get; init; }
    }

    private sealed record EquipmentSubOptionRateRow
    {
        public int Rarity { get; init; }

        public int OpenCount { get; init; }

        public int Rate { get; init; }
    }

    private sealed record EquipmentLevelRow
    {
        public int Level { get; init; }

        public int RequiredExp { get; init; }

        public int IsGrowSuboption { get; init; }

        public int Price { get; init; }

        public int RefineCost { get; init; }
    }

    private sealed record EquipmentExpItemRow
    {
        public long MasterEquipmentExpItemId { get; init; }

        public int Value { get; init; }
    }

    private sealed record EquipmentSellPriceRow
    {
        public int Rarity { get; init; }

        public int Price { get; init; }

        public int BaseExp { get; init; }
    }
}
