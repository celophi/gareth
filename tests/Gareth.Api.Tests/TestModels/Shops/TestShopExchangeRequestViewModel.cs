namespace Gareth.Api.Tests.TestModels.Shops;

public sealed record TestShopExchangeRequestViewModel
{
    public long MasterExchangeItemId { get; set; }

    public int Count { get; set; }

    public string? Hdr { get; set; }
}
