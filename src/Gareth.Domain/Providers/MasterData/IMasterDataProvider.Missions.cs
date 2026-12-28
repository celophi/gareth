namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    IReadOnlyList<MissionMasterInfo> Missions { get; }

    MissionMasterInfo? FindMission(long masterMissionId);

    IReadOnlyList<MissionAchievementMasterInfo> MissionAchievements { get; }

    IReadOnlyList<BingoSheetMasterInfo> BingoSheets { get; }
}
