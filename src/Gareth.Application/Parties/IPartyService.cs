using Gareth.Domain.Parties;
using Gareth.Domain.Players;

namespace Gareth.Application.Parties;

public interface IPartyService
{
    Task<(UserStatus UserStatus, IReadOnlyList<Party> Parties)> SetPartiesAsync(
        UserId userId, IReadOnlyList<Party> parties, int? selectedPartyId);

    Task<(UserStatus UserStatus, IReadOnlyList<MultiParty> MultiParties)> SetMultiPartiesAsync(
        UserId userId, IReadOnlyList<MultiParty> parties, int? selectedPartyId);

    Task<MultiParty> RecommendMultiPartyAsync(UserId userId, int partyId, int attributeType);

    Task<IReadOnlyList<SupportPartySlot>> SetSupportSlotsAsync(UserId userId, IReadOnlyList<SupportPartySlot> slots);

    Task<RecommendedParty> RecommendPartyAsync(UserId userId, int partyId, int attributeType);
}
