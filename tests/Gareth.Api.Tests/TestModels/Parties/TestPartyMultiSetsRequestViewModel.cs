namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestPartyMultiSetsRequestViewModel
{
    public int? PartyId { get; set; }

    public List<TestMultiPartyRequestViewModel?>? MultiParties { get; set; }

    public string? Hdr { get; set; }
}
