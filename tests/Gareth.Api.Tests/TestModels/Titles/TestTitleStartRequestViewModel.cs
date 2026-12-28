namespace Gareth.Api.Tests.TestModels.Titles;

public sealed record TestTitleStartRequestViewModel
{
    public int DummyParameter { get; set; }

    public int Language { get; set; }

    public string? Hdr { get; set; }
}
