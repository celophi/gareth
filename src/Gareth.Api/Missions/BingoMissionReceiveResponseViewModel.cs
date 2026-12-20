using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Missions;

namespace Gareth.Api.Missions;

public sealed record BingoMissionReceiveResponseViewModel(
    int Code,
    IReadOnlyList<MissionStructViewModel> UpdatedMissions,
    IReadOnlyList<PointStructViewModel> UpdatedPoints,
    RewardStructViewModel RewardMission,
    RewardStructViewModel Reward,
    IReadOnlyList<BingoMissionSheetStructViewModel> UpdatedBingoMissionSheets)
{
    public static BingoMissionReceiveResponseViewModel From(BingoReceipt receipt) => new(
        0,
        [.. receipt.Missions.Select(MissionStructViewModel.From)],
        [.. receipt.Points.Select(PointStructViewModel.From)],
        RewardStructViewModel.Empty.WithRewards(receipt.MissionRewards),
        RewardStructViewModel.Empty.WithRewards(receipt.SheetRewards),
        [.. receipt.Sheets.Select(BingoMissionSheetStructViewModel.From)]);
}
