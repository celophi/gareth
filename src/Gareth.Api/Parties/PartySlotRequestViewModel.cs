using Gareth.Domain.Parties;

namespace Gareth.Api.Parties;

public sealed record PartySlotRequestViewModel(
    string? MainCharacterId,
    string? SubCharacterId,
    long? MainScore,
    long? SubScore)
{
    public static PartySlot ToPartySlot(PartySlotRequestViewModel? slot) => new(
        slot?.MainCharacterId ?? string.Empty,
        slot?.SubCharacterId ?? string.Empty,
        slot?.MainScore ?? 0,
        slot?.SubScore ?? 0);
}
