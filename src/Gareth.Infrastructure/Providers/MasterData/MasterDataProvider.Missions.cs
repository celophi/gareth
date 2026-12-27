using System.Text.Json;
using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private const int OtherMissionCompleteUnlockingType = 1;

    private readonly Dictionary<long, MissionRow> missionRows = Load("MasterMission.json", ReadMissionRows, options.Directory);
    private readonly Dictionary<long, MissionAchievementRow> missionAchievementRows = Load(
        "MasterMissionAchievement.json", ReadMissionAchievementRows, options.Directory);
    private readonly Dictionary<long, BingoSheetRow> bingoSheetRows = Load("MasterBingoMissionSheet.json", ReadBingoSheetRows, options.Directory);
    private readonly Dictionary<long, List<BingoCellMasterInfo>> bingoCells = Load("MasterBingoMissionCell.json", ReadBingoCells, options.Directory);

    private Dictionary<long, MissionMasterInfo>? missions;
    private List<BingoSheetMasterInfo>? bingoSheets;

    public IReadOnlyList<MissionMasterInfo> Missions => [.. MissionsById.Values];

    public MissionMasterInfo? FindMission(long masterMissionId) => MissionsById.GetValueOrDefault(masterMissionId);

    public IReadOnlyList<MissionAchievementMasterInfo> MissionAchievements =>
        [.. missionAchievementRows.Values
            .OrderBy(row => row.FromLevel)
            .Select(row => new MissionAchievementMasterInfo(row.FromLevel, row.ToLevel, row.RequiredPoint, row.MasterRewardGroupId))];

    public IReadOnlyList<BingoSheetMasterInfo> BingoSheets => bingoSheets ??=
        [.. bingoSheetRows.Values
            .OrderBy(row => row.GroupId)
            .ThenBy(row => row.Index)
            .Select(row => new BingoSheetMasterInfo(
                row.MasterBingoMissionSheetId,
                row.GroupId,
                row.Index,
                [
                    row.BingoLineRewardGroupId1, row.BingoLineRewardGroupId2, row.BingoLineRewardGroupId3, row.BingoLineRewardGroupId4,
                    row.BingoLineRewardGroupId5, row.BingoLineRewardGroupId6, row.BingoLineRewardGroupId7, row.BingoLineRewardGroupId8,
                ],
                row.CompleteRewardGroupId,
                bingoCells.TryGetValue(row.MasterBingoMissionSheetId, out var cells) ? cells : [],
                ReleaseOf(row.ReleaseLabel)))];

    private Dictionary<long, MissionMasterInfo> MissionsById => missions ??= missionRows.Values.ToDictionary(
        row => row.MasterMissionId,
        row =>
        {
            var chapterIds = row.MasterMissionId switch
            {
                8001050045 => "210040001102,210040001202",
                8001050055 => "210040001110,210040001210",
                _ => row.ConditionValueA ?? string.Empty,
            };
            var release = row.MasterMissionId is 8001050045 or 8001050055
                ? ReleaseOf("release.event_tower1_close") with { CloseAt = null }
                : ReleaseOf(row.ReleaseLabel);

            return new MissionMasterInfo(
                row.MasterMissionId,
                row.MissionCategory,
                row.MissionType,
                row.MissionUnlockingType == OtherMissionCompleteUnlockingType ? row.UnlockingTriggerId : 0,
                row.ConditionValueN,
                chapterIds,
                row.ConditionValueB ?? string.Empty,
                row.MasterRewardGroupId,
                row.Point,
                release);
        });

    private static Dictionary<long, MissionRow> ReadMissionRows(Stream stream) =>
        JsonSerializer.Deserialize<List<MissionRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterMissionId);

    private static Dictionary<long, MissionAchievementRow> ReadMissionAchievementRows(Stream stream) =>
        JsonSerializer.Deserialize<List<MissionAchievementRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterMissionAchievementId);

    private static Dictionary<long, BingoSheetRow> ReadBingoSheetRows(Stream stream) =>
        JsonSerializer.Deserialize<List<BingoSheetRow>>(stream, SerializationOptions)!.ToDictionary(row => row.MasterBingoMissionSheetId);

    private static Dictionary<long, List<BingoCellMasterInfo>> ReadBingoCells(Stream stream) =>
        JsonSerializer.Deserialize<List<BingoCellRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterBingoMissionSheetId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderBy(row => row.Position).Select(row => new BingoCellMasterInfo(row.Position, row.MasterMissionId)).ToList());

    private sealed record MissionRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterMissionId { get; init; }

        public int MissionCategory { get; init; }

        public int MissionType { get; init; }

        public int MissionUnlockingType { get; init; }

        public long UnlockingTriggerId { get; init; }

        public int ConditionValueN { get; init; }

        public string? ConditionValueA { get; init; }

        public string? ConditionValueB { get; init; }

        public long MasterRewardGroupId { get; init; }

        public int Point { get; init; }
    }

    private sealed record MissionAchievementRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterMissionAchievementId { get; init; }

        public int FromLevel { get; init; }

        public int ToLevel { get; init; }

        public int RequiredPoint { get; init; }

        public long MasterRewardGroupId { get; init; }
    }

    private sealed record BingoSheetRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterBingoMissionSheetId { get; init; }

        public long GroupId { get; init; }

        public int Index { get; init; }

        public long BingoLineRewardGroupId1 { get; init; }

        public long BingoLineRewardGroupId2 { get; init; }

        public long BingoLineRewardGroupId3 { get; init; }

        public long BingoLineRewardGroupId4 { get; init; }

        public long BingoLineRewardGroupId5 { get; init; }

        public long BingoLineRewardGroupId6 { get; init; }

        public long BingoLineRewardGroupId7 { get; init; }

        public long BingoLineRewardGroupId8 { get; init; }

        public long CompleteRewardGroupId { get; init; }
    }

    private sealed record BingoCellRow
    {
        public long MasterBingoMissionSheetId { get; init; }

        public int Position { get; init; }

        public long MasterMissionId { get; init; }
    }
}
