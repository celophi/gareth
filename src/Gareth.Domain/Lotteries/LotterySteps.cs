using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Lotteries;

internal static class LotterySteps
{
    public static int After(int step, IReadOnlyList<LotteryStepMasterInfo> steps) =>
        steps.FirstOrDefault(row => row.Step == step) is { NextStep: > 0 } row ? row.NextStep : step + 1;
}
