using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Tutorials;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class PlayerDataMapping
{
    public static PlayerDataModel DataOf(Player player) => new PlayerDataModel
    {
        Number = player.Number.Value,
        Name = player.Profile.Name,
        Comment = player.Profile.Comment,
        Gender = (int)player.Profile.Gender,
        FavoriteMasterCharacterId = player.Profile.FavoriteMasterCharacterId,
        TitleIds = [.. player.Profile.TitleIds],
        StampGroupIds = [.. player.Profile.StampGroupIds],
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
        .WithLevelBooks(player)
        .WithHelperLog(player)
        .WithInvitation(player);

    public static Player PlayerOf(PlayerDataModel data) => Player.Reconstitute(new PlayerParts
    {
        Number = AccountNumber.From(data.Number),
        Version = data.Version,
        RegisteredAt = UnixTime.From(data.RegisteredAt),
        Profile = ProfileOf(data),
        Region = RegionOf(data),
        Rank = RankOf(data),
        TutorialLog = new TutorialLog(data.CompletedTutorialIds),
        Wallet = WalletMapping.WalletOf(data),
        Armory = ArmoryMapping.ArmoryOf(data),
        Roster = RosterMapping.RosterOf(data),
        PartyBook = PartyBookMapping.PartyBookOf(data),
        QuestLog = QuestLogMapping.QuestLogOf(data),
        StaminaBars = StaminaBarsMapping.StaminaBarsOf(data),
        GiftBox = GiftBoxMapping.GiftBoxOf(data),
        LaunchBonusesIssued = data.LaunchBonusesIssued,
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
        HelperLog = HelperLogMapping.HelperLogOf(data),
        Invitation = InvitationMapping.InvitationOf(data),
    });

    public static PlayerProfile ProfileOf(PlayerDataModel data) =>
        new(data.Name, data.Comment, (Gender)data.Gender, data.FavoriteMasterCharacterId) { TitleIds = data.TitleIds, StampGroupIds = data.StampGroupIds };

    public static UserRank RankOf(PlayerDataModel data) => new(data.RankExp, Math.Max(1, data.RankLevel));

    public static GameRegion RegionOf(PlayerDataModel data) => GameRegion.FromCode(data.Region) ?? GameRegion.Americas;
}
