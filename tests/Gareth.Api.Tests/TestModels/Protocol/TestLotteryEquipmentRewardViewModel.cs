namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestLotteryEquipmentRewardViewModel
{
    public required long MasterRewardId { get; init; }

    public required IReadOnlyList<long> MasterRewardIds { get; init; }

    public required IReadOnlyList<string> UserEquipmentIds { get; init; }
}
