namespace Gareth.Api.Tests.TestModels;

public record TestLotteryDrawRequestViewModel
{
    public long MasterLotteryId { get; set; }

    public string? Hdr { get; set; }
}
