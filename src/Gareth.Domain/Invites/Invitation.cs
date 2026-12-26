using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Invites;

public sealed class Invitation(AccountNumber? invitedBy, IEnumerable<InviteRewardCount> issued)
{
    private readonly Dictionary<long, int> _issued = issued.ToDictionary(count => count.MasterInviteConditionId, count => count.Count);

    public static Invitation Empty => new(null, []);

    public AccountNumber? InvitedBy { get; private set; } = invitedBy;

    public IReadOnlyList<InviteRewardCount> Issued =>
        [.. _issued.OrderBy(count => count.Key).Select(count => new InviteRewardCount(count.Key, count.Value))];

    public int IssuedOf(long masterInviteConditionId) => _issued.GetValueOrDefault(masterInviteConditionId);

    internal void Register(AccountNumber inviter) => InvitedBy = inviter;

    internal void Issue(long masterInviteConditionId, int count) => _issued[masterInviteConditionId] = count;
}
