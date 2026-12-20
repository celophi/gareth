using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Domain.Missions;

public sealed record BingoReceipt(
    IReadOnlyList<MissionProgress> Missions,
    IReadOnlyList<Balance> Points,
    GrantedRewards MissionRewards,
    GrantedRewards SheetRewards,
    IReadOnlyList<BingoSheetRecord> Sheets);
