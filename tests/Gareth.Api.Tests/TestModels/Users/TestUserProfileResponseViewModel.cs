using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestUserProfileResponseViewModel
{
    public required int Code { get; init; }

    public required TestUserStatusViewModel UserStatus { get; init; }

    public required IReadOnlyList<TestWeaponLevelViewModel> WeaponLevels { get; init; }
}
