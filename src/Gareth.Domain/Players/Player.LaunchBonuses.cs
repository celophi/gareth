using Gareth.Domain.Gifts;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public static IReadOnlyList<long> LaunchBonusRewardGroupIds { get; } =
    [
        420051000020,
        420051000021,
        420051000022,
        420051000023,
        420051000024,
        420051000025,
        420051000026,
        420051000027,
    ];

    public bool LaunchBonusesIssued { get; private set; }

    public bool SendLaunchBonuses(IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        if (LaunchBonusesIssued)
        {
            return false;
        }

        var groups = LaunchBonusRewardGroupIds.Select(masterDataProvider.QuestRewardsOf).ToList();
        if (groups.Any(rewards => rewards.Count == 0))
        {
            return false;
        }

        foreach (var reward in groups.SelectMany(rewards => rewards))
        {
            _giftBox.Send(reward.RewardType, reward.RewardItemId, reward.Quantity, GiftReasons.PreRegistration, now);
        }

        LaunchBonusesIssued = true;
        return true;
    }
}
