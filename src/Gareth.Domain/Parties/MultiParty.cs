namespace Gareth.Domain.Parties;

public sealed record MultiParty(
    int PartyId,
    IReadOnlyList<MultiPartySlot> Slots,
    IReadOnlyList<long> MasterItemIds,
    long MasterUserTitleId,
    long MasterUserTitleIdForEfficacy,
    long Score);
