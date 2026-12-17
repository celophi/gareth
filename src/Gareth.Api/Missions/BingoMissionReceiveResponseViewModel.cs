using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Missions;

public sealed record BingoMissionReceiveResponseViewModel(
    int Code,
    IReadOnlyList<MissionStructViewModel> UpdatedMissions,
    IReadOnlyList<PointStructViewModel> UpdatedPoints,
    RewardStructViewModel RewardMission,
    RewardStructViewModel Reward,
    IReadOnlyList<object> UpdatedBingoMissionSheets);
