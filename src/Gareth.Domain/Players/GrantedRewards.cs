using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed record GrantedRewards(
    IReadOnlyList<QuestRewardMasterInfo> Rewards,
    IReadOnlyList<LotteryEquipmentRoll> LotteryEquipmentRolls,
    IReadOnlyList<Balance> Items,
    IReadOnlyList<Balance> Points);
