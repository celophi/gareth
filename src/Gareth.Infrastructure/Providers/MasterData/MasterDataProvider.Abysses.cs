using System.Text.Json;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, AbyssRow> abysses = Load("MasterAbyss.json", ReadAbysses, options.Directory);
    private readonly Dictionary<int, int> abyssRecoveryPrices = Load(
        "MasterAbyssProduct.json", stream => ReadItemColumnByInt(stream, "SortOrder", "Price"), options.Directory);
    private readonly Dictionary<long, List<FloorRewardRow>> towerClearRewards = Load(
        "MasterRewardTowerClear.json", stream => ReadFloorRewards(stream, "MasterRewardTowerClearId", "MasterRewardTowerClearGroupId"), options.Directory);
    private readonly Dictionary<long, List<FloorRewardRow>> abyssClearRewards = Load(
        "MasterRewardAbyssClear.json", stream => ReadFloorRewards(stream, "MasterRewardAbyssClearId", "MasterRewardAbyssClearGroupId"), options.Directory);

    public IReadOnlyList<FloorRewardMasterInfo> TowerClearRewardsOf(long masterQuestEpisodeId) =>
        FloorRewardsOf(towerClearRewards, masterQuestEpisodeId);

    public IReadOnlyList<FloorRewardMasterInfo> AbyssClearRewardsOf(long masterQuestEpisodeId) =>
        FloorRewardsOf(abyssClearRewards, masterQuestEpisodeId);

    public IReadOnlyList<AbyssMasterInfo> Abysses() => [.. abysses.Values.Select(AbyssOf)];

    public AbyssMasterInfo? FindAbyss(long masterAbyssId) => abysses.TryGetValue(masterAbyssId, out var row) ? AbyssOf(row) : null;

    public AbyssMasterInfo? AbyssOfEpisode(long masterQuestEpisodeId) =>
        abysses.Values.FirstOrDefault(row => row.MasterQuestEpisodeId == masterQuestEpisodeId) is { } row ? AbyssOf(row) : null;

    public int AbyssRecoveryPriceOf(int sortOrder) =>
        abyssRecoveryPrices.TryGetValue(sortOrder, out var price)
            ? price
            : abyssRecoveryPrices.Count > 0 ? abyssRecoveryPrices.MaxBy(pair => pair.Key).Value : 0;

    private AbyssMasterInfo AbyssOf(AbyssRow row) => new(
        row.MasterAbyssId,
        row.MasterQuestEpisodeId,
        row.TopFloorNumber,
        row.TopSectionNumber,
        row.MaxChallengeCount,
        row.MaxRecoveryChallengeCount,
        row.DefaultCharacterUseCount,
        ReleaseOf(row.ReleaseLabel));

    private static Dictionary<long, AbyssRow> ReadAbysses(Stream stream) =>
        JsonSerializer.Deserialize<List<AbyssRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterAbyssId);

    private List<FloorRewardMasterInfo> FloorRewardsOf(Dictionary<long, List<FloorRewardRow>> rows, long masterQuestEpisodeId) =>
        rows.TryGetValue(masterQuestEpisodeId, out var group)
            ? [.. group.Select(row => new FloorRewardMasterInfo(row.Id, row.MasterRewardGroupId, row.TargetFloor, ReleaseOf(row.ReleaseLabel)))]
            : [];

    private static Dictionary<long, List<FloorRewardRow>> ReadFloorRewards(Stream stream, string idColumn, string groupColumn) =>
        JsonSerializer.Deserialize<List<JsonElement>>(stream, SerializationOptions)!
            .Select(row => (
                Group: row.GetProperty(groupColumn).GetInt64(),
                Row: new FloorRewardRow(
                    row.GetProperty(idColumn).GetInt64(),
                    row.GetProperty("MasterRewardGroupId").GetInt64(),
                    row.GetProperty("TargetFloor").GetInt32(),
                    row.TryGetProperty("ReleaseLabel", out var label) ? label.GetString() : null)))
            .GroupBy(pair => pair.Group)
            .ToDictionary(group => group.Key, group => group.Select(pair => pair.Row).OrderBy(row => row.TargetFloor).ToList());

    private sealed record AbyssRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterAbyssId { get; init; }

        public long MasterQuestEpisodeId { get; init; }

        public int TopFloorNumber { get; init; }

        public int TopSectionNumber { get; init; }

        public int MaxChallengeCount { get; init; }

        public int MaxRecoveryChallengeCount { get; init; }

        public int DefaultCharacterUseCount { get; init; }
    }

    private sealed record FloorRewardRow(long Id, long MasterRewardGroupId, int TargetFloor, string? ReleaseLabel);
}
