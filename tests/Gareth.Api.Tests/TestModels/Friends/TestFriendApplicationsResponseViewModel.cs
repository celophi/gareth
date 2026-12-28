namespace Gareth.Api.Tests.TestModels.Friends;

public sealed record TestFriendApplicationsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestFriendApplicationViewModel> Applications { get; init; }
}
