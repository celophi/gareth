using Gareth.Domain.Parties;

namespace Gareth.Application.Parties;

public sealed record PlayerParties(
    IReadOnlyList<Party> Parties,
    IReadOnlyList<MultiParty> MultiParties,
    IReadOnlyList<SupportPartySlot> SupportSlots);
