using Gareth.Domain.Invites;

namespace Gareth.Api.Invites;

public sealed record InviteStructViewModel(long MasterInviteConditionId, long RewardIssueCount)
{
    public static InviteStructViewModel From(InviteRewardCount count) => new(count.MasterInviteConditionId, count.Count);
}
