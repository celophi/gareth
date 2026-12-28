namespace Gareth.Api.Tests.TestModels.Abysses;

public sealed record TestAbyssRequestViewModel
{
    public long MasterAbyssId { get; set; }

    public int Quantity { get; set; }

    public string? Hdr { get; set; }
}
