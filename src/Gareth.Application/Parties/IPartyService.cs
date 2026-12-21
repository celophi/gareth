using Gareth.Domain.Parties;
using Gareth.Domain.Players;

namespace Gareth.Application.Parties;

public interface IPartyService
{
    Task<(UserStatus UserStatus, IReadOnlyList<MultiParty> MultiParties)> SetMultiPartiesAsync(
        string? userId, IReadOnlyList<MultiParty> parties, int? selectedPartyId);

    Task<MultiParty> RecommendMultiPartyAsync(string? userId, int partyId, int attributeType);

    Task<IReadOnlyList<SupportPartySlot>> SetSupportSlotsAsync(string? userId, IReadOnlyList<SupportPartySlot> slots);

    Task<RecommendedParty> RecommendPartyAsync(string? userId, int partyId, int attributeType);
}
