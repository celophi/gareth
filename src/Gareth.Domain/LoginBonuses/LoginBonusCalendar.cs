using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.LoginBonuses;

public sealed class LoginBonusCalendar(IEnumerable<LoginBonusRecord> records)
{
    public const int FirstLap = 1;

    private readonly Dictionary<long, LoginBonusRecord> _records = records.ToDictionary(loginBonus => loginBonus.MasterLoginBonusId);

    public static LoginBonusCalendar Empty => new([]);

    public IReadOnlyCollection<LoginBonusRecord> Records => _records.Values;

    internal IReadOnlyList<(LoginBonusRecord Record, LoginBonusContentMasterInfo Content)> ReceiveDue(
        IMasterDataProvider masterDataProvider, GameRegion region, DateTimeOffset now)
    {
        var lastReceivedAt = _records.Values.Select(loginBonus => (DateTimeOffset?)loginBonus.LastReceivedAt).Max();
        List<(LoginBonusRecord Record, LoginBonusContentMasterInfo Content)> received = [];

        foreach (var loginBonus in masterDataProvider.LoginBonuses.Where(loginBonus => IsRunning(loginBonus, lastReceivedAt, region, now)))
        {
            if (NextDay(loginBonus, masterDataProvider, region, now) is not { } next)
            {
                continue;
            }

            _records[loginBonus.MasterLoginBonusId] = next.Record;
            received.Add(next);
        }

        return received;
    }

    private bool IsRunning(LoginBonusMasterInfo loginBonus, DateTimeOffset? lastReceivedAt, GameRegion region, DateTimeOffset now)
    {
        if (!loginBonus.Release.IsOpenAt(now, region))
        {
            return false;
        }

        if (!loginBonus.IsForReturningPlayers || _records.ContainsKey(loginBonus.MasterLoginBonusId))
        {
            return true;
        }

        return lastReceivedAt is { } last && region.GameDateOf(now) - region.GameDateOf(last) >= TimeSpan.FromDays(loginBonus.TargetValue);
    }

    private (LoginBonusRecord Record, LoginBonusContentMasterInfo Content)? NextDay(
        LoginBonusMasterInfo loginBonus, IMasterDataProvider masterDataProvider, GameRegion region, DateTimeOffset now)
    {
        var last = _records.GetValueOrDefault(loginBonus.MasterLoginBonusId);
        if (last?.WasReceivedOn(now, region) == true)
        {
            return null;
        }

        var contents = masterDataProvider.LoginBonusContentsOf(loginBonus.MasterLoginBonusId);
        var lap = last?.LastReceivedLap ?? FirstLap;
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
