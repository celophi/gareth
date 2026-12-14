namespace Gareth.Domain.Players;

public sealed record Party(
    int PartyId,
    IReadOnlyList<PartySlot> Slots,
    IReadOnlyList<long> MasterItemIds,
    long MasterUserTitleId,
    long MasterUserTitleIdForEfficacy,
    long Score);
