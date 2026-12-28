namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestBingoMissionSheetViewModel
{
    public required long MasterBingoMissionSheetId { get; init; }

    public required int BingoLineCount { get; init; }
}
