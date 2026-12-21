using Gareth.Application.Players;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Parties;

internal class PartyService(
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IPartyService
{
    public Task<(UserStatus UserStatus, IReadOnlyList<MultiParty> MultiParties)> SetMultiPartiesAsync(
        string? userId, IReadOnlyList<MultiParty> parties, int? selectedPartyId) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            player.SetMultiParties(parties, selectedPartyId);

            return (player.StatusAt(timeProvider.GetUtcNow(), masterDataProvider), player.MultiPartiesOrStarter());
        });

    public Task<MultiParty> RecommendMultiPartyAsync(string? userId, int partyId, int attributeType) =>
        playerChanges.ApplyAsync(userId, player => player.RecommendMultiParty(partyId, attributeType, masterDataProvider));

    public Task<IReadOnlyList<SupportPartySlot>> SetSupportSlotsAsync(string? userId, IReadOnlyList<SupportPartySlot> slots) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            player.SetSupportSlots(slots);

            return player.SupportSlotsOrStarter();
        });

    public Task<RecommendedParty> RecommendPartyAsync(string? userId, int partyId, int attributeType) =>
        playerChanges.ApplyAsync(userId, player => player.RecommendParty(partyId, attributeType, masterDataProvider));
}
