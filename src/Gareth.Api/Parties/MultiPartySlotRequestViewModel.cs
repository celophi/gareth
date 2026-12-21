using Gareth.Domain.Parties;

namespace Gareth.Api.Parties;

public sealed record MultiPartySlotRequestViewModel(string? CharacterId, long? Score)
{
    public static MultiPartySlot ToMultiPartySlot(MultiPartySlotRequestViewModel? slot) =>
        new(slot?.CharacterId ?? string.Empty, slot?.Score ?? 0);
}
