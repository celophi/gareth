namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    IReadOnlyList<InviteMasterInfo> Invites { get; }

    IReadOnlyList<InviteConditionMasterInfo> InviteConditionsOf(long groupId);
}
