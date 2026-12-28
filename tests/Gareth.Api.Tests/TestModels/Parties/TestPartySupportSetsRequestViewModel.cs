namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestPartySupportSetsRequestViewModel
{
    public TestSupportPartyRequestViewModel? SupportParty { get; set; }

    public string? Hdr { get; set; }
}
