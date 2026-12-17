namespace Gareth.Api.Tests.TestModels;

public sealed record TestDummyParameterRequestViewModel
{
    public int DummyParameter { get; set; }

    public string? Hdr { get; set; }
}
