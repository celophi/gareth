using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed partial class Player
{
    public const long BeginnerLoginBonusId = 51000020001;

    public const long EverydayLoginBonusId = 51000000001;

    public const int FirstLoginBonusLap = 1;

    public IReadOnlyCollection<LoginBonusRecord> LoginBonuses => _loginBonuses.Values;

    public LoginBonusReceipt ReceiveLoginBonuses(IMasterDataProvider masterDataProvider, GameRegion? region, DateTimeOffset now)
    {
        Region = region ?? Region;
        var lastReceivedAt = _loginBonuses.Values.Select(loginBonus => (DateTimeOffset?)loginBonus.LastReceivedAt).Max();
        List<LoginBonusRecord> received = [];
        List<QuestRewardMasterInfo> rewards = [];

        foreach (var loginBonus in masterDataProvider.LoginBonuses.Where(loginBonus => IsRunning(loginBonus, lastReceivedAt, now)))
        {
            if (NextLoginBonusDay(loginBonus, masterDataProvider, now) is not var (record, content))
            {
                continue;
            }

            _loginBonuses[loginBonus.MasterLoginBonusId] = record;
            received.Add(record);
            rewards.AddRange(masterDataProvider.QuestRewardsOf(content.MasterRewardGroupId));
        }

        return new LoginBonusReceipt(received, Grant(rewards, [], 0, now));
    }

    private bool IsRunning(LoginBonusMasterInfo loginBonus, DateTimeOffset? lastReceivedAt, DateTimeOffset now)
    {
        if (!loginBonus.Release.IsOpenAt(now, Region))
        {
            return false;
        }

        if (!loginBonus.IsForReturningPlayers || _loginBonuses.ContainsKey(loginBonus.MasterLoginBonusId))
        {
            return true;
        }

        return lastReceivedAt is { } last && Region.GameDateOf(now) - Region.GameDateOf(last) >= TimeSpan.FromDays(loginBonus.TargetValue);
    }

    private (LoginBonusRecord Record, LoginBonusContentMasterInfo Content)? NextLoginBonusDay(
        LoginBonusMasterInfo loginBonus, IMasterDataProvider masterDataProvider, DateTimeOffset now)
    {
        var last = _loginBonuses.GetValueOrDefault(loginBonus.MasterLoginBonusId);
        if (last?.WasReceivedOn(now, Region) == true)
        {
            return null;
        }

        var contents = masterDataProvider.LoginBonusContentsOf(loginBonus.MasterLoginBonusId);
        var lap = last?.LastReceivedLap ?? FirstLoginBonusLap;
        var day = (last?.LastReceivedDay ?? 0) + 1;

        if (loginBonus.Repeats && contents.Count > 0 && day > contents.Max(content => content.Day))
        {
            lap += 1;
            day = 1;
        }

        return contents.FirstOrDefault(content => content.Day == day) is { } next
            ? (new LoginBonusRecord(loginBonus.MasterLoginBonusId, lap, day, now), next)
            : null;
    }
}
