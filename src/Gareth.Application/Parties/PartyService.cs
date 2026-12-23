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
    public Task<(UserStatus UserStatus, IReadOnlyList<Party> Parties)> SetPartiesAsync(
        UserId userId, IReadOnlyList<Party> parties, int? selectedPartyId) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            player.SetParties(parties, selectedPartyId);

            return (player.StatusAt(timeProvider.GetUtcNow(), masterDataProvider), player.PartiesWithPower(masterDataProvider));
        });

    public Task<(UserStatus UserStatus, IReadOnlyList<MultiParty> MultiParties)> SetMultiPartiesAsync(
        UserId userId, IReadOnlyList<MultiParty> parties, int? selectedPartyId) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            player.SetMultiParties(parties, selectedPartyId);

            return (player.StatusAt(timeProvider.GetUtcNow(), masterDataProvider), player.MultiPartiesWithPower(masterDataProvider));
        });

    public Task<MultiParty> RecommendMultiPartyAsync(UserId userId, int partyId, int attributeType) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            var party = player.RecommendMultiParty(partyId, attributeType, masterDataProvider);
            return player.MultiPartyWithPower(party, masterDataProvider);
        });

    public Task<IReadOnlyList<SupportPartySlot>> SetSupportSlotsAsync(UserId userId, IReadOnlyList<SupportPartySlot> slots) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            player.SetSupportSlots(slots);

            return player.SupportSlotsWithPower(masterDataProvider);
        });

    public Task<RecommendedParty> RecommendPartyAsync(UserId userId, int partyId, int attributeType) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            var recommended = player.RecommendParty(partyId, attributeType, masterDataProvider);
            return recommended with { Party = player.PartyWithPower(recommended.Party, masterDataProvider) };
        });
}
