namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record InviteRewardDataModel
{
    public long MasterInviteConditionId { get; init; }

    public int Count { get; init; }
}
