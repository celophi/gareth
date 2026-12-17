namespace Gareth.Api.Tests.TestModels;

public record TestBingoMissionReceiveRequestViewModel
{
    public long MasterBingoMissionSheetId { get; set; }

    public string? Hdr { get; set; }
}
