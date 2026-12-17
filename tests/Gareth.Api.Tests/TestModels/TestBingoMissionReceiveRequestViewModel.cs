namespace Gareth.Api.Tests.TestModels;

public sealed record TestBingoMissionReceiveRequestViewModel
{
    public long MasterBingoMissionSheetId { get; set; }

    public string? Hdr { get; set; }
}
