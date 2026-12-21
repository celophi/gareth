using Gareth.Domain.Parties;

namespace Gareth.Api.Parties;

public sealed record SupportPartySlotRequestViewModel(int? Attribute, string? CharacterId, long? Score)
{
    public SupportPartySlot ToSupportPartySlot() => new(Attribute ?? 0, CharacterId ?? string.Empty, Score ?? 0);
}
