using Gareth.Domain.Abysses;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record AbyssTicketStructViewModel(
    long MasterAbyssId,
    int ChallengeCount,
    int RecoveryChallengeCount,
    int DailyRecoveryChallengeCount,
    GameTime LastChallengedAt,
    GameTime LastRecoveredAt)
{
    public static AbyssTicketStructViewModel From(AbyssRecord abyss) => new(
        abyss.MasterAbyssId,
        abyss.ChallengeCount,
        abyss.RecoveryChallengeCount,
        abyss.DailyRecoveryChallengeCount,
        GameTime.Of(abyss.LastChallengedAt),
        GameTime.Of(abyss.LastRecoveredAt));
}
