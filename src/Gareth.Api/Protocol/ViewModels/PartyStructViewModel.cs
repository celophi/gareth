using Gareth.Domain.Parties;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record PartyStructViewModel(
    int PartyId,
    IReadOnlyList<PartySlotStructViewModel> Slots,
    IReadOnlyList<long> MasterItemIds,
    long MasterUserTitleId,
    long MasterUserTitleIdForEfficacy,
    long Score)
{
    public static PartyStructViewModel From(Party party) => new(
        party.PartyId,
        [.. party.Slots.Select(slot => new PartySlotStructViewModel(
            slot.MainCharacterId, slot.SubCharacterId, slot.MainScore, slot.SubScore))],
        party.MasterItemIds,
        party.MasterUserTitleId,
        party.MasterUserTitleIdForEfficacy,
        party.Score);
}
