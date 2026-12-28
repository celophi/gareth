using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public GrantedRewards CloseLotteryPoints(IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        List<Balance> closed = [];
        List<QuestRewardMasterInfo> rewards = [];

        foreach (var pointItem in masterDataProvider.LotteryPointItems)
        {
            var held = Items.Of(pointItem.MasterLotteryPointItemId).Quantity;
            if (held == 0 || pointItem.AutoExchangeRelease?.IsOpenAt(now, Region) != true)
            {
                continue;
            }

            rewards.AddRange(masterDataProvider.QuestRewardsOf(pointItem.AutoExchangeMasterRewardGroupId)
                .Select(reward => reward with { Quantity = reward.Quantity * held * pointItem.AutoExchangeRate }));
            closed.AddRange(_wallet.UseItems([new Balance(pointItem.MasterLotteryPointItemId, held)]));
        }

        var granted = Grant([.. rewards.Select(reward => reward.Reward)], 0, masterDataProvider, now);

        return granted with { Items = [.. closed, .. granted.Items] };
    }
}
