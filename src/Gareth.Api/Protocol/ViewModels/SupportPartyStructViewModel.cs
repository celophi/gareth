using Gareth.Domain.Parties;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record SupportPartyStructViewModel(IReadOnlyList<SupportPartySlotStructViewModel> Slots)
{
    public static SupportPartyStructViewModel From(IReadOnlyList<SupportPartySlot> slots) =>
        new([.. slots.Select(slot => new SupportPartySlotStructViewModel(slot.Attribute, slot.CharacterId, slot.Score))]);
}
