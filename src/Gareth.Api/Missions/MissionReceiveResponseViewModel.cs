using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Missions;

namespace Gareth.Api.Missions;

public sealed record MissionReceiveResponseViewModel(
    int Code,
    IReadOnlyList<MissionStructViewModel> UpdatedMissions,
    IReadOnlyList<PointStructViewModel> UpdatedPoints,
    RewardStructViewModel Reward)
{
    public static MissionReceiveResponseViewModel From(MissionReceipt receipt) => new(
        0,
        [.. receipt.Missions.Select(MissionStructViewModel.From)],
        [.. receipt.Points.Select(PointStructViewModel.From)],
        RewardStructViewModel.Empty.WithRewards(receipt.Granted));
}
