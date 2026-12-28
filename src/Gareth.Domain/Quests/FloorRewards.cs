using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Quests;

public static class FloorRewards
{
    public static IReadOnlyList<FloorRewardMasterInfo> ReachedBy(
        QuestChapterMasterInfo chapter,
        IReadOnlyList<FloorRewardMasterInfo> rewards,
        IMasterDataProvider masterDataProvider,
        DateTimeOffset now,
        GameRegion region)
    {
        var previous = masterDataProvider.GetQuestChapter(chapter.ChapterUnlockValue);
        var floorBelow = previous.MasterQuestEpisodeId == chapter.MasterQuestEpisodeId ? previous.ChapterNum : 0;

        return [
            .. rewards.Where(reward =>
                reward.TargetFloor > floorBelow && reward.TargetFloor <= chapter.ChapterNum && reward.Release.IsOpenAt(now, region)),
        ];
    }
}
