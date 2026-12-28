using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Shops;

public sealed record TestShopExchangeResponseViewModel
{
    public required int Code { get; init; }

    public required TestRewardViewModel Reward { get; init; }

    public required TestExchangeViewModel Exchange { get; init; }
}
