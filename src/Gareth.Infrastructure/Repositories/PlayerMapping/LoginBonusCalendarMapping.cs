using Gareth.Domain.LoginBonuses;
using Gareth.Domain.Players;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class LoginBonusCalendarMapping
{
    public static PlayerDataModel WithLoginBonusCalendar(this PlayerDataModel data, Player player) => data with
    {
        LoginBonuses = [.. player.LoginBonuses.Select(loginBonus => new LoginBonusDataModel
        {
            MasterLoginBonusId = loginBonus.MasterLoginBonusId,
            LastReceivedLap = loginBonus.LastReceivedLap,
            LastReceivedDay = loginBonus.LastReceivedDay,
            LastReceivedAt = loginBonus.LastReceivedAt.ToUnixTimeSeconds(),
        })],
    };

    public static LoginBonusCalendar LoginBonusCalendarOf(PlayerDataModel data) => new(
        data.LoginBonuses.Select(loginBonus => new LoginBonusRecord(
            loginBonus.MasterLoginBonusId,
            loginBonus.LastReceivedLap,
            loginBonus.LastReceivedDay,
            UnixTime.From(loginBonus.LastReceivedAt))));
}
