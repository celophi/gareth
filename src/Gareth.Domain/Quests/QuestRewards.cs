using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Quests;

public sealed record QuestRewards(
    IReadOnlyList<QuestRewardMasterInfo> Clear,
    IReadOnlyList<QuestRewardMasterInfo> Earned,
    IReadOnlyList<FloorRewardMasterInfo> TowerFloors,
    IReadOnlyList<FloorRewardMasterInfo> AbyssFloors)
{
    public IReadOnlyList<QuestRewardMasterInfo> All => [.. Clear, .. Earned];

    public static QuestRewards Of(
        QuestChapterMasterInfo chapter,
        bool isCleared,
        bool isFirstCleared,
        bool isAbyss,
        IEnumerable<long> foundRewardGroupIds,
        IMasterDataProvider masterDataProvider,
        DateTimeOffset now,
        GameRegion region)
    {
        IReadOnlyList<FloorRewardMasterInfo> FloorsOf(Func<long, IReadOnlyList<FloorRewardMasterInfo>> rowsOf) =>
            isFirstCleared ? FloorRewards.ReachedBy(chapter, rowsOf(chapter.MasterQuestEpisodeId), masterDataProvider, now, region) : [];

        var towerFloors = FloorsOf(masterDataProvider.TowerClearRewardsOf);
        var abyssFloors = isAbyss ? FloorsOf(masterDataProvider.AbyssClearRewardsOf) : [];
        IEnumerable<long> groupIds =
        [
            .. isFirstCleared ? [chapter.FirstClearMasterRewardGroupId] : Array.Empty<long>(),
            .. foundRewardGroupIds,
            .. towerFloors.Select(floor => floor.MasterRewardGroupId),
            .. abyssFloors.Select(floor => floor.MasterRewardGroupId),
        ];

        return new QuestRewards(
            isCleared ? masterDataProvider.QuestRewardsOf(chapter.ClearMasterRewardGroupId) : [],
            [.. groupIds.SelectMany(masterDataProvider.QuestRewardsOf)],
            towerFloors,
            abyssFloors);
    }
}
