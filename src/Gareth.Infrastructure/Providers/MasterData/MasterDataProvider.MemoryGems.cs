using System.Text.Json;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, long> episodeMemoryGemChapters = LoadEpisodeMemoryGemChapters(options.Directory);
    private readonly Dictionary<long, MemoryGemMasterInfo> memoryGems = Load("MasterMemoryGem.json", ReadMemoryGems, options.Directory);
    private readonly Dictionary<int, List<MemoryGemLevelMasterInfo>> memoryGemLevels = Load("MasterMemoryGemLevel.json", ReadMemoryGemLevels, options.Directory);
    private readonly Dictionary<(int Rarity, int LimitBreakCount), int> memoryGemMaxLevels = Load("MasterMemoryGemLimitBreak.json", ReadMemoryGemMaxLevels, options.Directory);
    private readonly Dictionary<int, int> memoryGemSellPrices = Load(
        "MasterMemoryGemSellPrice.json", stream => ReadItemColumn(stream, "Rarity", "Price").ToDictionary(pair => (int)pair.Key, pair => pair.Value), options.Directory);
    private readonly Dictionary<long, int> memoryGemExpItems = Load(
        "MasterMemoryGemExpItem.json", stream => ReadItemColumn(stream, "MasterMemoryGemExpItemId", "Value"), options.Directory);

    public MemoryGemMasterInfo? FindMemoryGem(long masterMemoryGemId) => memoryGems.GetValueOrDefault(masterMemoryGemId);

    public IReadOnlyList<MemoryGemLevelMasterInfo> MemoryGemLevelsOf(int masterMemoryGemLevelGroupId) =>
        memoryGemLevels.TryGetValue(masterMemoryGemLevelGroupId, out var rows) ? rows : [];

    public int MemoryGemMaxLevelOf(int rarity, int limitBreakCount) => memoryGemMaxLevels.GetValueOrDefault((rarity, limitBreakCount));

    public int MemoryGemSellPriceOf(int rarity) => memoryGemSellPrices.GetValueOrDefault(rarity);

    public int MemoryGemExpItemValueOf(long masterItemId) => memoryGemExpItems.GetValueOrDefault(masterItemId);

    private static Dictionary<long, long> LoadEpisodeMemoryGemChapters(string directory)
    {
        var gemsByEpisode = Load("MasterQuestEpisode.json", ReadEpisodeMemoryGems, directory);
        var chapters = Load("MasterQuestChapter.json", ReadMemoryGemAreas, directory);

        return chapters.Values
            .Where(chapter => chapter.Difficulty == NormalDifficulty && chapter.MemoryGemUnlockArea > 0
                && gemsByEpisode.ContainsKey(chapter.MasterQuestEpisodeId))
            .GroupBy(chapter => chapter.MasterQuestEpisodeId)
            .ToDictionary(
                group => group.MaxBy(chapter => chapter.MemoryGemUnlockArea)!.MasterQuestChapterId,
                group => gemsByEpisode[group.Key]);
    }

    private static Dictionary<long, long> ReadEpisodeMemoryGems(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestEpisodeRow>>(stream, SerializationOptions)!
            .Where(row => row.MasterMemoryGemId != 0)
            .ToDictionary(row => row.MasterQuestEpisodeId, row => row.MasterMemoryGemId);

    private static Dictionary<long, QuestChapterRow> ReadMemoryGemAreas(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestChapterRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterQuestChapterId);

    private static Dictionary<long, MemoryGemMasterInfo> ReadMemoryGems(Stream stream) =>
        JsonSerializer.Deserialize<List<MemoryGemRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterMemoryGemId, row => new MemoryGemMasterInfo(
                row.MasterMemoryGemId,
                row.Rarity,
                row.MasterMemoryGemLevelGroupId,
                row.MemoryGemType,
                row.LimitbreakTargetMemoryGemId,
                row.LimitbreakMaterialMemoryGemId)
            {
                MasterMemoryGemStatusId = row.MasterMemoryGemStatusId,
            });

    private static Dictionary<int, List<MemoryGemLevelMasterInfo>> ReadMemoryGemLevels(Stream stream) =>
        JsonSerializer.Deserialize<List<MemoryGemLevelRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterMemoryGemLevelGroupId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderBy(row => row.Level)
                    .Select(row => new MemoryGemLevelMasterInfo(row.Level, row.RequiredExp, row.Price, row.RefineCost))
                    .ToList());

    private static Dictionary<(int Rarity, int LimitBreakCount), int> ReadMemoryGemMaxLevels(Stream stream) =>
        JsonSerializer.Deserialize<List<MemoryGemLimitBreakRow>>(stream, SerializationOptions)!
            .ToDictionary(row => (row.Rarity, row.LimitBreakCount), row => row.MaxLevel);

    private sealed record MemoryGemRow
    {
        public long MasterMemoryGemId { get; init; }

        public int Rarity { get; init; }

        public int MasterMemoryGemLevelGroupId { get; init; }

        public long MasterMemoryGemStatusId { get; init; }

        public int MemoryGemType { get; init; }

        public long LimitbreakTargetMemoryGemId { get; init; }

        public long LimitbreakMaterialMemoryGemId { get; init; }
    }

    private sealed record MemoryGemLevelRow
    {
        public int MasterMemoryGemLevelGroupId { get; init; }

        public int Level { get; init; }

        public int RequiredExp { get; init; }

        public int Price { get; init; }

        public int RefineCost { get; init; }
    }

    private sealed record MemoryGemLimitBreakRow
    {
        public int Rarity { get; init; }

        public int LimitBreakCount { get; init; }

        public int MaxLevel { get; init; }
    }
}
