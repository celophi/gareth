using Gareth.Domain.Players;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Tutorials;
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

        return data is null ? null : Unmap(data);
    }

    public async Task<bool> TryUpdateAsync(Player player) => await database.UpdatePlayerAsync(Map(player)) == PlayerSave.Saved;

    public async Task<IReadOnlyList<PlayerName>> ListNamesAsync() =>
        [.. (await database.ListPlayerNamesAsync()).Select(data => new PlayerName(AccountNumber.From(data.Number), data.Name))];

    public async Task<IReadOnlyList<PlayerCard>> GetCardsAsync(IReadOnlyCollection<AccountNumber> numbers) =>
        [.. (await database.ListPlayerCardsAsync([.. numbers.Select(number => number.Value)])).Select(CardOf)];

    public async Task<IReadOnlyList<PlayerCard>> ListCardsAsync() => [.. (await database.ListPlayerCardsAsync(null)).Select(CardOf)];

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

    private static PlayerCard CardOf(PlayerDataModel data)
    {
        var registeredAt = UnixTime.From(data.RegisteredAt);

        return new PlayerCard(
            AccountNumber.From(data.Number),
            data.Name,
            new UserRank(data.RankExp, Math.Max(1, data.RankLevel)),
            data.FavoriteMasterCharacterId,
            PartyBookMapping.PartyBookOf(data).SelectedTitleId,
            registeredAt,
            data.MissionsSeenAt is { } seenAt ? UnixTime.From(seenAt) : registeredAt);
    }

    private static PlayerDataModel Map(Player player) => player.HasMissionsToSettle
        ? throw new InvalidOperationException(
            $"Player {player.Number.Value} has mission counts nobody settled. Change players through IPlayerChanges, which settles them before it saves.")
        : DataOf(player);

    private static PlayerDataModel DataOf(Player player) => new PlayerDataModel
    {
        Number = player.Number.Value,
        Name = player.Profile.Name,
        Comment = player.Profile.Comment,
        Gender = (int)player.Profile.Gender,
        FavoriteMasterCharacterId = player.Profile.FavoriteMasterCharacterId,
        TitleIds = [.. player.Profile.TitleIds],
        CompletedTutorialIds = [.. player.CompletedTutorialIds],
        Region = player.Region.Code,
        RankExp = player.Rank.Exp,
        RankLevel = player.Rank.Level,
        RegisteredAt = player.RegisteredAt.ToUnixTimeSeconds(),
        Version = player.Version,
    }
        .WithWallet(player)
        .WithArmory(player)
        .WithRoster(player)
        .WithPartyBook(player)
        .WithQuestLog(player)
        .WithStaminaBars(player)
        .WithGiftBox(player)
        .WithLotteryBook(player)
        .WithExchangeLedger(player)
        .WithLoginBonusCalendar(player)
        .WithMemoryGemCase(player)
        .WithMissionLog(player)
        .WithAbyssLog(player)
        .WithEpisodeTicketBook(player)
        .WithRankingLog(player)
        .WithLevelBooks(player);

    private static Player Unmap(PlayerDataModel data) => Player.Reconstitute(new PlayerParts
    {
        Number = AccountNumber.From(data.Number),
        Version = data.Version,
        RegisteredAt = UnixTime.From(data.RegisteredAt),
        Profile = new PlayerProfile(data.Name, data.Comment, (Gender)data.Gender, data.FavoriteMasterCharacterId) { TitleIds = data.TitleIds },
        Region = GameRegion.FromCode(data.Region) ?? GameRegion.Americas,
        Rank = new UserRank(data.RankExp, Math.Max(1, data.RankLevel)),
        TutorialLog = new TutorialLog(data.CompletedTutorialIds),
        Wallet = WalletMapping.WalletOf(data),
        Armory = ArmoryMapping.ArmoryOf(data),
        Roster = RosterMapping.RosterOf(data),
        PartyBook = PartyBookMapping.PartyBookOf(data),
        QuestLog = QuestLogMapping.QuestLogOf(data),
        StaminaBars = StaminaBarsMapping.StaminaBarsOf(data),
        GiftBox = GiftBoxMapping.GiftBoxOf(data),
        LotteryBook = LotteryBookMapping.LotteryBookOf(data),
        ExchangeLedger = ExchangeLedgerMapping.ExchangeLedgerOf(data),
        LoginBonusCalendar = LoginBonusCalendarMapping.LoginBonusCalendarOf(data),
        MemoryGemCase = MemoryGemCaseMapping.MemoryGemCaseOf(data),
        MissionLog = MissionLogMapping.MissionLogOf(data),
        AbyssLog = AbyssLogMapping.AbyssLogOf(data),
        TicketBook = EpisodeTicketBookMapping.EpisodeTicketBookOf(data),
        RankingLog = RankingLogMapping.RankingLogOf(data),
        LinkLevelBook = LevelBookMapping.LinkLevelBookOf(data),
        WeaponLevelBook = LevelBookMapping.WeaponLevelBookOf(data),
    });
}
