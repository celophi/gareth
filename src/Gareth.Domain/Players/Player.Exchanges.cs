using Gareth.Domain.Exchanges;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    private const int CharacterRewardType = 3;

    public IReadOnlyCollection<ExchangeRecord> Exchanges => _exchanges.Values;

    public ExchangeOutcome Exchange(
        ExchangeItemMasterInfo item, int count, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (count <= 0)
        {
            throw new GameException(GameErrorType.ExchangeInvalid, $"Exchange {item.MasterExchangeItemId} asks for {count}.");
        }

        EnsureUnlocked(item, masterDataProvider, now);

        var exchanged = ExchangedCountOf(item, now);
        if (item.IsLimited && exchanged + count > item.LimitCount)
        {
            throw new GameException(
                GameErrorType.ExchangeLimitReached,
                $"Exchange {item.MasterExchangeItemId} allows {item.LimitCount}; the player has {exchanged} and asks for {count}.");
        }

        var rewards = masterDataProvider.QuestRewardsOf(item.MasterRewardGroupId);
        if (rewards.Any(reward => reward.RewardType is not (CharacterRewardType or QuestRewardMasterInfo.GemRewardType
                or QuestRewardMasterInfo.ItemRewardType or QuestRewardMasterInfo.WeaponRewardType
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
            now);

        var record = new ExchangeRecord(item.MasterExchangeItemId, exchanged + count, now);
        _exchanges[item.MasterExchangeItemId] = record;

        return new ExchangeOutcome(
            record,
            characters,
            gifts,
            [.. granted.Items, .. spent.Where(_ => item.ConsumeType == ExchangeItemMasterInfo.ItemConsumeType)],
            [.. granted.Points, .. spent.Where(_ => item.ConsumeType == ExchangeItemMasterInfo.PointConsumeType)],
            granted.Gems ?? (item.ConsumeType == ExchangeItemMasterInfo.GemConsumeType ? Gems : null))
        {
            Weapons = granted.Weapons,
        };
    }

    private int ExchangedCountOf(ExchangeItemMasterInfo item, DateTimeOffset now) =>
        _exchanges.TryGetValue(item.MasterExchangeItemId, out var record) ? record.CountAt(item.ResetType, now, Region) : 0;

    private void EnsureUnlocked(ExchangeItemMasterInfo item, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (item.UnlockTargetMasterExchangeItemId == 0)
        {
            return;
        }

        var target = masterDataProvider.FindExchangeItem(item.UnlockTargetMasterExchangeItemId);
        if (target is { IsLimited: true } && ExchangedCountOf(target, now) < target.LimitCount)
        {
            throw new GameException(
                GameErrorType.ExchangeLocked,
                $"Exchange {item.MasterExchangeItemId} opens when exchange {target.MasterExchangeItemId} is sold out.");
        }
    }

    private IReadOnlyList<Balance> SpendOnExchange(ExchangeItemMasterInfo item, int cost)
    {
        switch (item.ConsumeType)
        {
            case ExchangeItemMasterInfo.GemConsumeType:
                SpendGems(cost, $"Exchange {item.MasterExchangeItemId}");
                return [];
            case ExchangeItemMasterInfo.PointConsumeType:
                if (!Points.TrySpend([new Balance(item.ConsumeItemId, cost)]))
                {
                    throw new GameException(
                        item.ConsumeItemId == Balances.LucrePointId ? GameErrorType.LucreInsufficient : GameErrorType.PointsInsufficient,
                        $"Exchange {item.MasterExchangeItemId} costs {cost} of point {item.ConsumeItemId}.");
                }

                return [Points.Of(item.ConsumeItemId)];
            default:
                if (!Items.TrySpend([new Balance(item.ConsumeItemId, cost)]))
                {
                    throw new GameException(
                        GameErrorType.ItemsInsufficient, $"Exchange {item.MasterExchangeItemId} costs {cost} of item {item.ConsumeItemId}.");
                }

                return [Items.Of(item.ConsumeItemId)];
        }
    }
}
