namespace Gareth.Api.Tests.TestModels;

public sealed record TestGiftReceiveRequestViewModel
{
    public IReadOnlyList<string>? GiftIds { get; set; }

    public string? Hdr { get; set; }
}
