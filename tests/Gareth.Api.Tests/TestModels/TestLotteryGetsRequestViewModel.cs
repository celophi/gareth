namespace Gareth.Api.Tests.TestModels;

public sealed record TestLotteryGetsRequestViewModel
{
    public List<long>? MasterLotteryShopIds { get; set; }

    public string? Hdr { get; set; }
}
