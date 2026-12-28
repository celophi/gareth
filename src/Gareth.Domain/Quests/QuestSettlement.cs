using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Quests;

public sealed record QuestSettlement(
    QuestChapterRecord Before,
    QuestChapterRecord After,
    IReadOnlyList<QuestDropMasterInfo> Drops,
    IReadOnlyList<long> ShownDropIds,
    IReadOnlyList<TreasureChestMasterInfo> NewTreasureChests,
    IReadOnlyList<QuestMissionMasterInfo> NewMissions,
    bool IsCleared)
{
    public bool IsFirstCleared => IsCleared && After.ClearCount == 1;

    public IReadOnlyList<long> FoundRewardGroupIds =>
    [
        .. NewTreasureChests.Select(chest => chest.MasterRewardGroupId),
        .. Drops.Select(drop => drop.MasterRewardGroupId),
        .. NewMissions.Select(mission => mission.MasterRewardGroupId),
    ];
}
