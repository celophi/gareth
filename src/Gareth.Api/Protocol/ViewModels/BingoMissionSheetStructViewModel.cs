using Gareth.Domain.Missions;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record BingoMissionSheetStructViewModel(long MasterBingoMissionSheetId, int BingoLineCount)
{
    public static BingoMissionSheetStructViewModel From(BingoSheetRecord sheet) => new(sheet.MasterBingoMissionSheetId, sheet.LineCount);
}
