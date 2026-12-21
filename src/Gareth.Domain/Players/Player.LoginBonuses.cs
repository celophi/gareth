using Gareth.Domain.LoginBonuses;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const long BeginnerLoginBonusId = 51000020001;

    public const long EverydayLoginBonusId = 51000000001;

    public const int FirstLoginBonusLap = LoginBonusCalendar.FirstLap;

    public IReadOnlyCollection<LoginBonusRecord> LoginBonuses => _loginBonusCalendar.Records;

    public LoginBonusReceipt ReceiveLoginBonuses(IMasterDataProvider masterDataProvider, GameRegion? region, DateTimeOffset now)
    {
        Region = region ?? Region;
        var received = _loginBonusCalendar.ReceiveDue(masterDataProvider, Region, now);
        List<QuestRewardMasterInfo> rewards = [.. received.SelectMany(day => masterDataProvider.QuestRewardsOf(day.Content.MasterRewardGroupId))];

        return new LoginBonusReceipt([.. received.Select(day => day.Record)], Grant([.. rewards.Select(reward => reward.Reward)], 0, masterDataProvider, now));
    }
}
