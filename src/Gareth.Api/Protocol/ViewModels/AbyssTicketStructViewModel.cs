using Gareth.Domain.Abysses;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record AbyssTicketStructViewModel(
    long MasterAbyssId,
    int ChallengeCount,
    int RecoveryChallengeCount,
    int DailyRecoveryChallengeCount,
    long LastChallengedAt,
    long LastRecoveredAt)
{
    public static AbyssTicketStructViewModel From(AbyssRecord abyss) => new(
        abyss.MasterAbyssId,
        abyss.ChallengeCount,
        abyss.RecoveryChallengeCount,
        abyss.DailyRecoveryChallengeCount,
        abyss.LastChallengedAt?.ToUnixTimeSeconds() ?? 0,
        abyss.LastRecoveredAt?.ToUnixTimeSeconds() ?? 0);
}
