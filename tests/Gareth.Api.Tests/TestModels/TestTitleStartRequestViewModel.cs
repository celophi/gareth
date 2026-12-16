namespace Gareth.Api.Tests.TestModels;

public record TestTitleStartRequestViewModel
{
    public int DummyParameter { get; set; }

    public int Language { get; set; }

    public string? Hdr { get; set; }
}
