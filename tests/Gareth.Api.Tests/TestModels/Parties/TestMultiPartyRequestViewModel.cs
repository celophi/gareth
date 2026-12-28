namespace Gareth.Api.Tests.TestModels.Parties;

public sealed record TestMultiPartyRequestViewModel
{
    public int PartyId { get; set; }

    public List<TestMultiPartySlotRequestViewModel?>? Slots { get; set; }

    public List<long>? MasterItemIds { get; set; }

    public long? MasterUserTitleId { get; set; }

    public long? MasterUserTitleIdForEfficacy { get; set; }

    public long? Score { get; set; }
}
