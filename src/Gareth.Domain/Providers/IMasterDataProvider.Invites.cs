namespace Gareth.Domain.Providers;

public partial interface IMasterDataProvider
{
    IReadOnlyList<InviteMasterInfo> Invites { get; }

    IReadOnlyList<InviteConditionMasterInfo> InviteConditionsOf(long groupId);
}
