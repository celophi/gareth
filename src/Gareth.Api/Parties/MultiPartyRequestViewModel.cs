using Gareth.Domain.Parties;

namespace Gareth.Api.Parties;

public sealed record MultiPartyRequestViewModel(
    int PartyId,
    IReadOnlyList<MultiPartySlotRequestViewModel?>? Slots,
    IReadOnlyList<long>? MasterItemIds,
    long? MasterUserTitleId,
    long? MasterUserTitleIdForEfficacy,
    long? Score)
{
    public MultiParty ToMultiParty() => new(
        PartyId,
        [.. (Slots ?? []).Select(MultiPartySlotRequestViewModel.ToMultiPartySlot)],
        MasterItemIds ?? [],
        MasterUserTitleId ?? 0,
        MasterUserTitleIdForEfficacy ?? 0,
        Score ?? 0);
}
