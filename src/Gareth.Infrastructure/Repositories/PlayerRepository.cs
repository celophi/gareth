using Gareth.Domain.Players;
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

    public async Task<IReadOnlyList<Player>> ListAsync() =>
        [.. (await database.ListPlayersAsync()).Select(Unmap)];

    private static PlayerDataModel Map(Player player) => new PlayerDataModel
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
        .WithRankingLog(player);

    private static Player Unmap(PlayerDataModel data) => Player.Reconstitute(
        AccountNumber.From(data.Number),
        new PlayerProfile(data.Name, data.Comment, (Gender)data.Gender, data.FavoriteMasterCharacterId) { TitleIds = data.TitleIds },
        new TutorialLog(data.CompletedTutorialIds),
        GameRegion.FromCode(data.Region) ?? GameRegion.Americas,
        new UserRank(data.RankExp, Math.Max(1, data.RankLevel)),
        UnixTime.From(data.RegisteredAt),
        WalletMapping.WalletOf(data),
        ArmoryMapping.ArmoryOf(data),
        RosterMapping.RosterOf(data),
        PartyBookMapping.PartyBookOf(data),
        QuestLogMapping.QuestLogOf(data),
        StaminaBarsMapping.StaminaBarsOf(data),
        GiftBoxMapping.GiftBoxOf(data),
        LotteryBookMapping.LotteryBookOf(data),
        ExchangeLedgerMapping.ExchangeLedgerOf(data),
        LoginBonusCalendarMapping.LoginBonusCalendarOf(data),
        MemoryGemCaseMapping.MemoryGemCaseOf(data),
        MissionLogMapping.MissionLogOf(data),
        data.Version,
        AbyssLogMapping.AbyssLogOf(data),
        EpisodeTicketBookMapping.EpisodeTicketBookOf(data),
        RankingLogMapping.RankingLogOf(data));
}
