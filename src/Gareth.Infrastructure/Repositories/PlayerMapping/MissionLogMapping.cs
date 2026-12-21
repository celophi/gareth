using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class MissionLogMapping
{
    public static PlayerDataModel WithMissionLog(this PlayerDataModel data, Player player) => data with
    {
        Missions = [.. player.MissionRecords.Select(mission => new MissionDataModel
        {
            MasterMissionId = mission.MasterMissionId,
            Count = mission.Count,
            Status = (int)mission.Status,
        })],
        BingoSheets = [.. player.BingoSheets.Select(sheet => new BingoSheetDataModel
        {
            MasterBingoMissionSheetId = sheet.MasterBingoMissionSheetId,
            LineCount = sheet.LineCount,
        })],
        MissionsSeenAt = player.MissionsSeenAt?.ToUnixTimeSeconds(),
    };

    public static MissionLog MissionLogOf(PlayerDataModel data) => new(
        data.Missions.Select(mission => new MissionRecord(mission.MasterMissionId, mission.Count, (MissionStatus)mission.Status)),
        data.BingoSheets.Select(sheet => new BingoSheetRecord(sheet.MasterBingoMissionSheetId, sheet.LineCount)),
        UnixTime.FromOrNull(data.MissionsSeenAt));
}
