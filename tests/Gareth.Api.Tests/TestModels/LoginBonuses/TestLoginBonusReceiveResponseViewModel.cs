using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.LoginBonuses;

public sealed record TestLoginBonusReceiveResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestLoginBonusViewModel> UpdatedLoginBonuses { get; init; }

    public required TestRewardViewModel Reward { get; init; }
}
