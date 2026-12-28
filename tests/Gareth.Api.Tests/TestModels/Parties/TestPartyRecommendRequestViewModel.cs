namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestPartyRecommendRequestViewModel
{
    public int? PartyId { get; set; }

    public int? AttributeType { get; set; }

    public string? Hdr { get; set; }
}
