using Gareth.Domain.Friends;
using Gareth.Domain.Invites;
using Gareth.Domain.Players;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Repositories.PlayerMapping;

namespace Gareth.Infrastructure.Repositories;

internal class PlayerRepository(IGameDatabaseProvider database) : IPlayerRepository
{
    public async Task<Player> AddIfAbsentAsync(Player player)
    {
        await database.InsertPlayerIfAbsentAsync(Map(player));

        return await GetByNumberAsync(player.Number) ?? player;
    }

    public async Task<Player?> GetByNumberAsync(AccountNumber number)
    {
        var data = await database.GetPlayerByNumberAsync(number.Value);

        return data is null ? null : PlayerDataMapping.PlayerOf(data);
    }

    public async Task<bool> TryUpdateAsync(Player player) => await database.UpdatePlayerAsync(Map(player)) == DocumentSave.Saved;

    public async Task<IReadOnlyList<PlayerName>> ListNamesAsync() =>
        [.. (await database.ListPlayerNamesAsync()).Select(data => new PlayerName(AccountNumber.From(data.Number), data.Name))];

    public async Task<IReadOnlyList<PlayerCard>> GetCardsAsync(IReadOnlyCollection<AccountNumber> numbers) =>
        [.. (await database.ListPlayerCardsAsync(NumbersOf(numbers))).Select(CardOf)];

    public async Task<IReadOnlyList<PlayerCard>> ListTopRankCardsAsync(IReadOnlyCollection<AccountNumber> excluded, int count) =>
        [.. (await database.ListSuggestedPlayerCardsAsync(NumbersOf(excluded), null, count)).Select(CardOf)];

    public async Task<IReadOnlyList<PlayerCard>> ListCardsNearRankAsync(int rankLevel, IReadOnlyCollection<AccountNumber> excluded, int count) =>
        [.. (await database.ListSuggestedPlayerCardsAsync(NumbersOf(excluded), rankLevel, count)).Select(CardOf)];

    public async Task<IReadOnlyList<FriendHelperSheet>> GetHelperSheetsAsync(IReadOnlyCollection<AccountNumber> numbers) =>
        [.. (await database.ListFriendHelpersAsync(NumbersOf(numbers))).Select(HelperSheetOf)];

    public async Task<HelperUseSheet?> GetHelperUseSheetAsync(AccountNumber number) =>
        await database.GetHelperUsesAsync(number.Value) is { } data
            ? new HelperUseSheet(HelperLogMapping.HelperLogOf(data), PlayerDataMapping.RegionOf(data))
            : null;

    public async Task<IReadOnlyList<RankingEntrant>> ListRankingEntrantsAsync(long masterEventId) =>
        [
            .. (await database.ListRankedPlayersAsync(masterEventId))
                .Select(data => RankingLogMapping.RankingLogOf(data).RecordOf(masterEventId).Best is { } run
                    ? new RankingEntrant(
                        UserId.For(AccountNumber.From(data.Number)).Value,
                        data.Name,
                        new UserRank(data.RankExp, Math.Max(1, data.RankLevel)),
                        data.FavoriteMasterCharacterId,
                        UnixTime.From(data.RegisteredAt),
                        run)
                    : null)
                .OfType<RankingEntrant>(),
        ];

    public async Task<IReadOnlyList<Invitee>> ListInviteesAsync(AccountNumber inviter) =>
        [.. (await database.ListInviteesAsync(inviter.Value)).Select(InvitationMapping.InviteeOf)];

    private static long[] NumbersOf(IReadOnlyCollection<AccountNumber> numbers) => [.. numbers.Select(number => number.Value)];

    private static FriendHelperSheet HelperSheetOf(PlayerDataModel data) => new(
        AccountNumber.From(data.Number),
        PlayerDataMapping.ProfileOf(data),
        PlayerDataMapping.RankOf(data),
        PlayerDataMapping.RegionOf(data),
        UnixTime.From(data.RegisteredAt),
        StaminaBarsMapping.StaminaBarsOf(data),
        PartyBookMapping.PartyBookOf(data),
        RosterMapping.RosterOf(data),
        ArmoryMapping.ArmoryOf(data),
        MemoryGemCaseMapping.MemoryGemCaseOf(data));

    private static PlayerCard CardOf(PlayerDataModel data)
    {
        var registeredAt = UnixTime.From(data.RegisteredAt);

        return new PlayerCard(
            AccountNumber.From(data.Number),
            data.Name,
            PlayerDataMapping.RankOf(data),
            data.FavoriteMasterCharacterId,
            PartyBookMapping.PartyBookOf(data).SelectedTitleId,
            registeredAt,
            data.MissionsSeenAt is { } seenAt ? UnixTime.From(seenAt) : registeredAt);
    }

    private static PlayerDataModel Map(Player player) => player.HasMissionsToSettle
        ? throw new InvalidOperationException(
            $"Player {player.Number.Value} has mission counts nobody settled. Change players through IPlayerChanges, which settles them before it saves.")
        : PlayerDataMapping.DataOf(player);
}
