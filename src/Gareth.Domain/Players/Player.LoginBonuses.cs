using Gareth.Domain.Gifts;
using Gareth.Domain.LoginBonuses;
using Gareth.Domain.Providers.MasterData;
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
        List<(QuestRewardMasterInfo, long)> rewards =
        [
            .. received.SelectMany(day => masterDataProvider.QuestRewardsOf(day.Content.MasterRewardGroupId)
                .Select(reward => (reward, GiftReasonOf(day.Record.MasterLoginBonusId)))),
        ];

        return new LoginBonusReceipt([.. received.Select(day => day.Record)], GrantOrSend(rewards, masterDataProvider, now));
    }

    private static long GiftReasonOf(long masterLoginBonusId) =>
        masterLoginBonusId == EverydayLoginBonusId ? GiftReasons.StandardLoginBonus : GiftReasons.SpecialLoginBonus;
}
