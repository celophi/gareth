using Gareth.Domain.Players;

namespace Gareth.Domain.Invites;

public sealed record InviteSummary(string InviteCode, IReadOnlyList<InviteRewardCount> Issued, GrantedRewards Granted);
