using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Lotteries;

public sealed record TestLotteryGetsResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestLotteryViewModel> Lotteries { get; init; }

    public required IReadOnlyList<object> TrialParties { get; init; }
}
