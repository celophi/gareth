using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public ItemSale SellItem(Balance sold, int price)
    {
        if (price <= 0 || sold.Quantity <= 0)
        {
            throw new GameException(GameErrorType.ItemNotSellable);
        }

        _wallet.SpendItems([sold]);
        _wallet.ReceivePoints([new Balance(Balances.LucrePointId, price * sold.Quantity)]);

        return new ItemSale(Items.Of(sold.MasterId), Points.Of(Balances.LucrePointId));
    }

    private GrantedRewards Grant(
        IReadOnlyList<QuestRewardMasterInfo> rewards,
        int lucre,
        IEquipmentLotteryService equipmentLotteryService,
        IMasterDataProvider masterDataProvider,
        DateTimeOffset now)
    {
        List<LotteryEquipmentRoll> rolls =
            [.. rewards.Where(reward => reward.IsLotteryEquipment).Select(reward => equipmentLotteryService.Roll(this, reward))];

        return Grant([.. rewards, .. rolls.SelectMany(roll => roll.RolledRewards)], rolls, lucre, masterDataProvider, now);
    }

    private GrantedRewards Grant(
        IReadOnlyList<QuestRewardMasterInfo> received,
        IReadOnlyList<LotteryEquipmentRoll> rolls,
        int lucre,
        IMasterDataProvider masterDataProvider,
        DateTimeOffset now)
    {
        var gems = QuantitiesOf(received, QuestRewardMasterInfo.GemRewardType).Sum(balance => balance.Quantity);
        _wallet.ReceiveGems(gems);
        var (memoryGems, heldMemoryGems) = KeepMemoryGems(
            QuantitiesOf(received, QuestRewardMasterInfo.MemoryGemRewardType), masterDataProvider, now);

        return new(
            received,
            rolls,
            _wallet.ReceiveItems(QuantitiesOf(received, QuestRewardMasterInfo.ItemRewardType)),
            _wallet.ReceivePoints(
                QuantitiesOf(received, QuestRewardMasterInfo.PointRewardType).Append(new Balance(Balances.LucrePointId, lucre))),
            gems > 0 ? Gems : null)
        {
            Weapons = KeepWeapons(QuantitiesOf(received, QuestRewardMasterInfo.WeaponRewardType).Select(weapon => weapon.MasterId), now),
            MemoryGems = memoryGems,
            Gifts = heldMemoryGems,
        };
    }

    private static IEnumerable<Balance> QuantitiesOf(IEnumerable<QuestRewardMasterInfo> rewards, int rewardType) =>
        rewards.Where(reward => reward.RewardType == rewardType).Select(reward => new Balance(reward.RewardItemId, reward.Quantity));
}
