using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Users;

public sealed record TestUserExtendsResponseViewModel
{
    public required int Code { get; init; }

    public required TestUserStatusViewModel UserStatus { get; init; }

    public required TestGemViewModel Gem { get; init; }
}
