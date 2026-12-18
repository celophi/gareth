using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Equipments;

public interface IEquipmentLotteryService
{
    LotteryEquipmentRoll Roll(Player player, QuestRewardMasterInfo lotteryReward);
}
