using Gareth.Domain.Parties;

namespace Gareth.Api.Parties;

public sealed record PartyRequestViewModel(
    int PartyId,
    IReadOnlyList<PartySlotRequestViewModel?>? Slots,
    IReadOnlyList<long>? MasterItemIds,
    long? MasterUserTitleId,
    long? MasterUserTitleIdForEfficacy,
    long? Score)
{
    public Party ToParty() => new(
        PartyId,
        [.. (Slots ?? []).Select(PartySlotRequestViewModel.ToPartySlot)],
        MasterItemIds ?? [],
        MasterUserTitleId ?? 0,
        MasterUserTitleIdForEfficacy ?? 0,
        Score ?? 0);
}
