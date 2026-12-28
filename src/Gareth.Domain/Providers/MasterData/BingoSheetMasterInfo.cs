using Gareth.Domain.SharedKernel;
namespace Gareth.Domain.Providers.MasterData;

public sealed record BingoSheetMasterInfo(
    long MasterBingoMissionSheetId,
    long GroupId,
    int Index,
    IReadOnlyList<long> LineRewardGroupIds,
    long CompleteRewardGroupId,
    IReadOnlyList<BingoCellMasterInfo> Cells,
    ReleaseWindow Release)
{
    public const int LineCount = 8;

    public long LineRewardGroupIdOf(int line) => line >= 1 && line <= LineRewardGroupIds.Count ? LineRewardGroupIds[line - 1] : 0;
}
