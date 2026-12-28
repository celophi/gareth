using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Home;

public sealed record TestHomeUpdateResponseViewModel
{
    public required int Code { get; init; }

    public required TestUserStatusViewModel UserStatus { get; init; }

    public required IReadOnlyList<TestGiftViewModel> Gifts { get; init; }

    public required IReadOnlyList<object> Missions { get; init; }

    public required int ReceiveFriendApplicationsCount { get; init; }
}
