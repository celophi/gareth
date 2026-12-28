namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestSupportPartyRequestViewModel
{
    public List<TestSupportPartySlotRequestViewModel?>? Slots { get; set; }
}
