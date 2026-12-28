using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Quests;

public sealed record EventPointBonus(int RankNormal, int RankHard, int CharacterNormal, int CharacterHard, IReadOnlyList<QuestRewardMasterInfo> Paid)
{
    public static EventPointBonus None { get; } = new(0, 0, 0, 0, []);

    public static EventPointBonus Of(
        QuestChapterMasterInfo chapter,
        int rankRate,
        int characterRate,
        IEnumerable<QuestRewardMasterInfo> clearRewards,
        IEnumerable<QuestRewardMasterInfo> dropRewards)
    {
        var clear = clearRewards.ToList();
        var drops = dropRewards.ToList();
        var normal = PointsOf(clear, chapter.EventPointId);
        var hard = PointsOf(clear, chapter.HardEventPointId);
        var bonus = new EventPointBonus(
            ShareOf(normal, rankRate),
            ShareOf(hard, rankRate),
            ShareOf(normal, characterRate),
            ShareOf(hard, characterRate),
            []);

        return bonus with
        {
            Paid =
            [
                .. PaymentOf(chapter.EventPointId, bonus.RankNormal + bonus.CharacterNormal + DropBonusOf(drops, chapter.EventPointId, rankRate + characterRate)),
                .. PaymentOf(chapter.HardEventPointId, bonus.RankHard + bonus.CharacterHard + DropBonusOf(drops, chapter.HardEventPointId, rankRate + characterRate)),
            ],
        };
    }

    private static int PointsOf(IEnumerable<QuestRewardMasterInfo> rewards, long pointId) =>
        pointId == 0 ? 0 : rewards.Where(reward => IsPoint(reward, pointId)).Sum(reward => reward.Quantity);

    private static int DropBonusOf(IEnumerable<QuestRewardMasterInfo> rewards, long pointId, int rate) =>
        pointId == 0 ? 0 : rewards.Where(reward => IsPoint(reward, pointId)).Sum(reward => ShareOf(reward.Quantity, rate));

    private static bool IsPoint(QuestRewardMasterInfo reward, long pointId) =>
        reward.RewardType == RewardType.Point && reward.RewardItemId == pointId;

    private static int ShareOf(int quantity, int rate) => (int)((long)quantity * rate / QuestCampaignMasterInfo.FullRatio);

    private static IEnumerable<QuestRewardMasterInfo> PaymentOf(long pointId, int quantity) =>
        quantity > 0 ? [new QuestRewardMasterInfo(0, 0, RewardType.Point, pointId, quantity)] : [];
}
