namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestMultiPartyViewModel
{
    public required int PartyId { get; init; }

    public required IReadOnlyList<TestMultiPartySlotViewModel> Slots { get; init; }

    public required IReadOnlyList<long> MasterItemIds { get; init; }

    public required long MasterUserTitleId { get; init; }

    public required long MasterUserTitleIdForEfficacy { get; init; }

    public required long Score { get; init; }
}
