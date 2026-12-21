using Gareth.Domain.Parties;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record MultiPartyStructViewModel(
    int PartyId,
    IReadOnlyList<MultiPartySlotStructViewModel> Slots,
    IReadOnlyList<long> MasterItemIds,
    long MasterUserTitleId,
    long MasterUserTitleIdForEfficacy,
    long Score)
{
    public static MultiPartyStructViewModel From(MultiParty party) => new(
        party.PartyId,
        [.. party.Slots.Select(slot => new MultiPartySlotStructViewModel(slot.CharacterId, slot.Score))],
        party.MasterItemIds,
        party.MasterUserTitleId,
        party.MasterUserTitleIdForEfficacy,
        party.Score);
}
