using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Equipments;

public sealed record LotteryEquipmentRoll(
    QuestRewardMasterInfo LotteryReward,
    IReadOnlyList<QuestRewardMasterInfo> RolledRewards,
    IReadOnlyList<EquipmentRecord> RolledEquipments);
