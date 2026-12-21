using Gareth.Domain.LoginBonuses;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record LoginBonusStructViewModel(
    long MasterLoginBonusId,
    int LastReceivedLap,
    int LastReceivedDay,
    GameTime LastReceivedAt)
{
    public static LoginBonusStructViewModel From(LoginBonusRecord loginBonus) => new(
        loginBonus.MasterLoginBonusId,
        loginBonus.LastReceivedLap,
        loginBonus.LastReceivedDay,
        GameTime.Of(loginBonus.LastReceivedAt));
}
