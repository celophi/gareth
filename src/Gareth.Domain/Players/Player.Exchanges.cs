using Gareth.Domain.Exchanges;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public IReadOnlyCollection<ExchangeRecord> Exchanges => _exchangeLedger.Records;

    public ExchangeOutcome Exchange(
        ExchangeItemMasterInfo item, int count, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var exchanged = _exchangeLedger.CheckExchange(item, count, masterDataProvider, Region, now);

        var rewards = masterDataProvider.QuestRewardsOf(item.MasterRewardGroupId);
        if (rewards.Any(reward => reward.RewardType is not (RewardType.Character or RewardType.Gem or RewardType.Item
                or RewardType.MemoryGem or RewardType.Weapon or RewardType.Point)))
        {
            throw new GameException(
                GameErrorType.RewardNotSupported, $"Exchange {item.MasterExchangeItemId} gives a reward this server does not keep.");
        }

        var spent = SpendOnExchange(item, item.Amount * count, now);
        var granted = Grant([.. rewards.Select(reward => reward.Reward.Times(count))], 0, masterDataProvider, now);

        var record = _exchangeLedger.Record(item, exchanged + count, now);

        return new ExchangeOutcome(
            record,
            granted.Characters,
            granted.Gifts,
            [.. granted.Items, .. spent.Where(_ => item.ConsumeType == ExchangeItemMasterInfo.ItemConsumeType)],
            [.. granted.Points, .. spent.Where(_ => item.ConsumeType == ExchangeItemMasterInfo.PointConsumeType)],
            granted.Gems ?? (item.ConsumeType == ExchangeItemMasterInfo.GemConsumeType ? Gems : null))
        {
            Weapons = granted.Weapons,
            OwnedWeapons = granted.OwnedWeapons,
            MemoryGems = granted.MemoryGems,
        };
    }

    private IReadOnlyList<Balance> SpendOnExchange(ExchangeItemMasterInfo item, int cost, DateTimeOffset now)
    {
        switch (item.ConsumeType)
        {
            case ExchangeItemMasterInfo.GemConsumeType:
                _wallet.SpendGems(cost, "A shop exchange", $"Exchange {item.MasterExchangeItemId}", now);
                return [];
            case ExchangeItemMasterInfo.PointConsumeType:
                return [_wallet.SpendPoint(
                    new Balance(item.ConsumeItemId, cost), $"Exchange {item.MasterExchangeItemId} costs {cost} of point {item.ConsumeItemId}.")];
            default:
                _wallet.SpendItems(
                    [new Balance(item.ConsumeItemId, cost)], $"Exchange {item.MasterExchangeItemId} costs {cost} of item {item.ConsumeItemId}.");

                return [Items.Of(item.ConsumeItemId)];
        }
    }
}
