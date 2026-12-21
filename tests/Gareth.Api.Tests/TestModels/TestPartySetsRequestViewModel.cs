namespace Gareth.Api.Tests.TestModels;

public sealed record TestPartySetsRequestViewModel
{
    public int? PartyId { get; set; }

    public List<TestPartyRequestViewModel?>? Parties { get; set; }

    public string? Hdr { get; set; }
}
