using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Missions;

public sealed record TestBingoMissionReceiveResponseViewModel
{
    public required int Code { get; init; }

    public required IReadOnlyList<TestMissionViewModel> UpdatedMissions { get; init; }

    public required IReadOnlyList<TestPointViewModel> UpdatedPoints { get; init; }

    public required TestRewardViewModel RewardMission { get; init; }

    public required TestRewardViewModel Reward { get; init; }

    public required IReadOnlyList<TestBingoMissionSheetViewModel> UpdatedBingoMissionSheets { get; init; }
}
