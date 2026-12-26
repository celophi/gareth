using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers;

public sealed record InviteMasterInfo(
    long MasterInviteId,
    long SenderConditionGroupId,
    long ReceiverConditionGroupId,
    DateTimeOffset? ValidRegisteredAt,
    ReleaseWindow Release);
