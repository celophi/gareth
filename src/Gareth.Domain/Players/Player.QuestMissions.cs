using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    private List<QuestMissionMasterInfo> AchieveQuestMissions(
        QuestPlay play, QuestChapterMasterInfo masterInfo, IMasterDataProvider masterDataProvider)
    {
        var missions = masterDataProvider.QuestMissionsOf(masterInfo.MasterQuestMissionGroupId);
        if (!play.IsCleared || missions.Count == 0)
        {
            return [];
        }

        var record = QuestChapterAt(play.MasterQuestChapterId);
        var rank = masterDataProvider.FindQuestTimeRank(masterInfo.MasterQuestTimeRankId)?.RankOf(play.ClearTime) ?? 0;
        var achieved = record.ClearedMasterQuestMissionIds
            .Union(missions.Where(mission => IsAchieved(mission, play, rank)).Select(mission => mission.MasterQuestMissionId))
            .ToHashSet();
        var tasks = missions.Where(mission => mission.MissionType != (int)QuestMissionType.Complete).ToList();
        if (tasks.Count > 0 && tasks.All(mission => achieved.Contains(mission.MasterQuestMissionId)))
        {
            achieved.UnionWith(missions
                .Where(mission => mission.MissionType == (int)QuestMissionType.Complete)
                .Select(mission => mission.MasterQuestMissionId));
        }

        var newMissions = missions
            .Where(mission => achieved.Contains(mission.MasterQuestMissionId))
            .Where(mission => !record.ClearedMasterQuestMissionIds.Contains(mission.MasterQuestMissionId))
            .ToList();
        _questChapters[play.MasterQuestChapterId] = record with
        {
            ClearedMasterQuestMissionIds =
                [.. record.ClearedMasterQuestMissionIds.Concat(newMissions.Select(mission => mission.MasterQuestMissionId))],
        };

        return newMissions;
    }

    private static bool IsAchieved(QuestMissionMasterInfo mission, QuestPlay play, int rank) =>
        (QuestMissionType)mission.MissionType switch
        {
            QuestMissionType.ClearRank => rank >= mission.RequiredValue,
            QuestMissionType.NotContinue => true,
            QuestMissionType.DeadCharacter => play.KnockOuts <= mission.RequiredValue,
            _ => false,
        };
}
