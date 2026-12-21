using Gareth.Domain.Characters;
using Gareth.Domain.Exchanges;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    private const int CharacterRewardType = GiftBox.CharacterRewardType;

    public IReadOnlyCollection<ExchangeRecord> Exchanges => _exchangeLedger.Records;

    public ExchangeOutcome Exchange(
        ExchangeItemMasterInfo item, int count, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var exchanged = _exchangeLedger.CheckExchange(item, count, masterDataProvider, Region, now);

        var rewards = masterDataProvider.QuestRewardsOf(item.MasterRewardGroupId);
        if (rewards.Any(reward => reward.RewardType is not (CharacterRewardType or QuestRewardMasterInfo.GemRewardType
                or QuestRewardMasterInfo.ItemRewardType or QuestRewardMasterInfo.MemoryGemRewardType or QuestRewardMasterInfo.WeaponRewardType
                or QuestRewardMasterInfo.PointRewardType)))
        {
            throw new GameException(
                GameErrorType.RewardNotSupported, $"Exchange {item.MasterExchangeItemId} gives a reward this server does not keep.");
        }

        var spent = SpendOnExchange(item, item.Amount * count);

        List<CharacterRecord> characters = [];
        List<GiftRecord> gifts = [];
        foreach (var reward in rewards.Where(reward => reward.RewardType == CharacterRewardType))
        {
            var character = masterDataProvider.GetCharacter(reward.RewardItemId);
            foreach (var (grantedCharacter, gift) in Enumerable.Range(0, reward.Quantity * count)
                .Select(_ => GrantCharacterOrGift(character, masterDataProvider, now)).ToList())
            {
                characters.AddRange(grantedCharacter is null ? [] : [grantedCharacter]);
                gifts.AddRange(gift is null ? [] : [gift]);
            }
        }

        var granted = Grant(
            [.. rewards.Where(reward => reward.RewardType != CharacterRewardType).Select(reward => reward with { Quantity = reward.Quantity * count })],
            [],
            0,
            masterDataProvider,
            now);

        var record = _exchangeLedger.Record(item, exchanged + count, now);

        return new ExchangeOutcome(
            record,
            characters,
            [.. gifts, .. granted.Gifts],
            [.. granted.Items, .. spent.Where(_ => item.ConsumeType == ExchangeItemMasterInfo.ItemConsumeType)],
            [.. granted.Points, .. spent.Where(_ => item.ConsumeType == ExchangeItemMasterInfo.PointConsumeType)],
            granted.Gems ?? (item.ConsumeType == ExchangeItemMasterInfo.GemConsumeType ? Gems : null))
        {
            Weapons = granted.Weapons,
            MemoryGems = granted.MemoryGems,
        };
    }

    private IReadOnlyList<Balance> SpendOnExchange(ExchangeItemMasterInfo item, int cost)
    {
        switch (item.ConsumeType)
        {
            case ExchangeItemMasterInfo.GemConsumeType:
                _wallet.SpendGems(cost, $"Exchange {item.MasterExchangeItemId}");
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
