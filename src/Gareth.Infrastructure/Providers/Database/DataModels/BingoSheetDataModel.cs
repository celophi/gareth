namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record BingoSheetDataModel
{
    public long MasterBingoMissionSheetId { get; init; }

    public int LineCount { get; init; }
}
