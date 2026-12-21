namespace Gareth.Api.Tests.TestModels;

public sealed record TestSupportPartyRequestViewModel
{
    public List<TestSupportPartySlotRequestViewModel?>? Slots { get; set; }
}
