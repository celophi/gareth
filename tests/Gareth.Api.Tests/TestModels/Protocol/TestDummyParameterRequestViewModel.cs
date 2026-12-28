namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestDummyParameterRequestViewModel
{
    public int DummyParameter { get; set; }

    public string? Hdr { get; set; }
}
