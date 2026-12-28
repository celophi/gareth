namespace Gareth.Api.Tests.TestModels.Lotteries;

public sealed record TestLotteryDrawRequestViewModel
{
    public long MasterLotteryId { get; set; }

    public string? Hdr { get; set; }
}
