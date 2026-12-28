using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Equipments;

public interface IEquipmentLotteryService
{
    LotteryEquipmentRoll Roll(Player player, QuestRewardMasterInfo lotteryReward);
}
