namespace Gareth.Api.Tests.TestModels;

public record TestDummyParameterRequestViewModel
{
    public int DummyParameter { get; set; }

    public string? Hdr { get; set; }
}
