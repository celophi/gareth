using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed record LotteryEquipmentRoll(
    QuestRewardMasterInfo LotteryReward,
    IReadOnlyList<QuestRewardMasterInfo> RolledRewards);
