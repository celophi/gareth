namespace Gareth.Api.Parties;

public sealed record MultiPartyRequestViewModel(
    int PartyId,
    IReadOnlyList<MultiPartySlotRequestViewModel?>? Slots,
    IReadOnlyList<long>? MasterItemIds,
    long? MasterUserTitleId,
    long? MasterUserTitleIdForEfficacy,
    long? Score);
