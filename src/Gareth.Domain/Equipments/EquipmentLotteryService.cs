using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Equipments;

internal class EquipmentLotteryService(
    IMasterDataProvider masterDataProvider,
    IRandomProvider randomProvider,
    IEquipmentSubOptionService subOptionService,
    TimeProvider timeProvider) : IEquipmentLotteryService
{
    public LotteryEquipmentRoll Roll(Player player, QuestRewardMasterInfo lotteryReward)
    {
        var rewards = new List<QuestRewardMasterInfo>();
        var equipments = new List<EquipmentRecord>();

        var groups = masterDataProvider.LotteryEquipmentsOf(lotteryReward.RewardItemId).GroupBy(row => row.Group).ToList();

        foreach (var group in Enumerable.Repeat(groups, lotteryReward.Quantity).SelectMany(roll => roll))
        {
            var row = randomProvider.PickWeighted([.. group.Where(CanBeGranted)], candidate => candidate.Rate);

            if (row is { IsFixedReward: true })
            {
                rewards.Add(masterDataProvider.FindReward(row.MasterRewardId)!);
            }
            else if (row is not null)
            {
                equipments.Add(GrantEquipment(player, row));
            }
        }

        return new LotteryEquipmentRoll(lotteryReward, rewards, equipments);
    }

    private bool CanBeGranted(LotteryEquipmentMasterInfo row) =>
        row.IsFixedReward
            ? masterDataProvider.FindReward(row.MasterRewardId) is not null
            : PiecesOf(row).Count > 0;

    private List<EquipmentMasterInfo> PiecesOf(LotteryEquipmentMasterInfo row) =>
        [.. masterDataProvider.EquipmentsOf(row.MasterLotteryEquipmentSeriesGroupId)
            .Where(row.Allows)
            .Where(piece => masterDataProvider.EquipmentMainOptionsOf(piece.EquipmentType).Count > 0)];

    private EquipmentRecord GrantEquipment(Player player, LotteryEquipmentMasterInfo row)
    {
        var piece = randomProvider.Pick(PiecesOf(row));
        var mainOption = randomProvider.Pick(masterDataProvider.EquipmentMainOptionsOf(piece.EquipmentType));

        return player.GrantEquipment(
            piece.MasterEquipmentId,
            row.Rarity,
            mainOption.MasterEquipmentMainOptionId,
            subOptionService.RollInitial(row.Rarity, mainOption),
            timeProvider.GetUtcNow());
    }
}
