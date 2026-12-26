using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Invites;

namespace Gareth.Api.Invites;

public sealed record InviteCodeResponseViewModel(
    int Code,
    string InviteCode,
    IReadOnlyList<InviteStructViewModel> Invites,
    RewardStructViewModel Reward)
{
    public static InviteCodeResponseViewModel From(InviteSummary summary) =>
        new(
            0,
            summary.InviteCode,
            [.. summary.Issued.Select(InviteStructViewModel.From)],
            RewardStructViewModel.Empty.WithRewards(summary.Granted));
}
