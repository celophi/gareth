namespace Gareth.Api.Tests.TestModels.Invites;

public sealed record TestInviteViewModel
{
    public required long MasterInviteConditionId { get; init; }

    public required long RewardIssueCount { get; init; }
}
