using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Staminas;

public sealed record TestStaminaRecoveryResponseViewModel
{
    public required int Code { get; init; }

    public required TestUserStatusViewModel UpdatedUserStatus { get; init; }

    public required TestGemViewModel UpdatedGem { get; init; }

    public required IReadOnlyList<TestItemViewModel> UpdatedItems { get; init; }
}
