using Gareth.Application.Players;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Parties;

internal class PartyService(
    IPlayerChanges playerChanges,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    TimeProvider timeProvider) : IPartyService
{
    public async Task<IReadOnlyList<Party>> GetPartiesAsync(UserId userId) =>
        (await GetAsync(userId)).PartiesWithPower(masterDataProvider);

    public Task<(UserStatus UserStatus, IReadOnlyList<Party> Parties)> SetPartiesAsync(
        UserId userId, IReadOnlyList<Party> parties, int? selectedPartyId) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            player.SetParties(parties, selectedPartyId);

            return (player.StatusAt(timeProvider.GetUtcNow(), masterDataProvider), player.PartiesWithPower(masterDataProvider));
        });

    public async Task<IReadOnlyList<MultiParty>> GetMultiPartiesAsync(UserId userId) =>
        (await GetAsync(userId)).MultiPartiesWithPower(masterDataProvider);

    public Task<(UserStatus UserStatus, IReadOnlyList<MultiParty> MultiParties)> SetMultiPartiesAsync(
        UserId userId, IReadOnlyList<MultiParty> parties, int? selectedPartyId) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            player.SetMultiParties(parties, selectedPartyId);

            return (player.StatusAt(timeProvider.GetUtcNow(), masterDataProvider), player.MultiPartiesWithPower(masterDataProvider));
        });

    public Task<MultiParty> RecommendMultiPartyAsync(UserId userId, int partyId, int attributeType) =>
        playerChanges.ApplyAsync(userId, player => player.RecommendMultiParty(partyId, attributeType, masterDataProvider));

    public async Task<IReadOnlyList<SupportPartySlot>> GetSupportSlotsAsync(UserId userId) =>
        (await GetAsync(userId)).SupportSlotsWithPower(masterDataProvider);

    public Task<IReadOnlyList<SupportPartySlot>> SetSupportSlotsAsync(UserId userId, IReadOnlyList<SupportPartySlot> slots) =>
        playerChanges.ApplyAsync(userId, player =>
        {
            player.SetSupportSlots(slots);

            return player.SupportSlotsWithPower(masterDataProvider);
        });

    public Task<RecommendedParty> RecommendPartyAsync(UserId userId, int partyId, int attributeType) =>
        playerChanges.ApplyAsync(userId, player => player.RecommendParty(partyId, attributeType, masterDataProvider));

    private async Task<Player> GetAsync(UserId userId) =>
        await playerRepository.GetByNumberAsync(userId.AccountNumber)
            ?? throw new GameException(GameErrorType.PlayerNotFound);
}
