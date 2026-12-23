using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Players;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Api.Users;

public sealed record UserGetsResponseViewModel
{
    public int Code { get; init; }

    public IReadOnlyList<ItemStructViewModel> Items { get; init; } = [];

    public IReadOnlyList<CharacterStructViewModel> Characters { get; init; } = [];

    public IReadOnlyList<MemoryGemStructViewModel> MemoryGems { get; init; } = [];

    public IReadOnlyList<EquipmentStructViewModel> Equipments { get; init; } = [];

    public IReadOnlyList<MultiPartyStructViewModel> MultiParties { get; init; } = [];

    public IReadOnlyList<PartyStructViewModel> Parties { get; init; } = [];

    public IReadOnlyList<PointStructViewModel> Points { get; init; } = [];

    public IReadOnlyList<SupportPartyStructViewModel> SupportParties { get; init; } = [];

    public IReadOnlyList<object> Costumes { get; init; } = [];

    public IReadOnlyList<WeaponStructViewModel> Weapons { get; init; } = [];

    public IReadOnlyList<WeaponLevelStructViewModel> WeaponLevels { get; init; } = [];

    public IReadOnlyList<LinkLevelStructViewModel> LinkLevels { get; init; } = [];

    public IReadOnlyList<QuestChapterStructViewModel> QuestChapters { get; init; } = [];

    public IReadOnlyList<object> QuestStatuses { get; init; } = [];

    public IReadOnlyList<QuestEpisodeTicketStructViewModel> QuestEpisodeTickets { get; init; } = [];

    public IReadOnlyList<object> Stamps { get; init; } = [];

    public IReadOnlyList<TitleStructViewModel> Titles { get; init; } = [];

    public IReadOnlyList<TutorialStructViewModel> Tutorials { get; init; } = [];

    public IReadOnlyList<ExchangeStructViewModel> Exchanges { get; init; } = [];

    public IReadOnlyList<LotteryStructViewModel> Lotteries { get; init; } = [];

    public IReadOnlyList<BingoMissionSheetStructViewModel> BingoMissionSheets { get; init; } = [];

    public IReadOnlyList<RankingPartyStructViewModel> RankingParties { get; init; } = [];

    public IReadOnlyList<AbyssStructViewModel> Abysses { get; init; } = [];

    public IReadOnlyList<AbyssTicketStructViewModel> AbyssTickets { get; init; } = [];

    public IReadOnlyList<AbyssCharacterStructViewModel> AbyssCharacters { get; init; } = [];

    public IReadOnlyList<object> Tokens { get; init; } = [];

    public static UserGetsResponseViewModel From(
        Player player, IPlayerService playerService, IMasterDataProvider masterDataProvider, DateTimeOffset now) => new()
    {
        Tutorials = [.. player.CompletedTutorialIds.Select(id => new TutorialStructViewModel(id))],
        Characters = [.. player.AllCharacters().Select(character => CharacterStructViewModel.From(player.ViewOf(character)))],
        Items = [.. player.Items.All.Select(ItemStructViewModel.From)],
        Points = [.. player.Points.All.Select(PointStructViewModel.From)],
        Equipments = [.. player.Equipments.Select(EquipmentStructViewModel.From)],
        MemoryGems = [.. player.MemoryGems.Select(MemoryGemStructViewModel.From)],
        Weapons = [.. playerService.WeaponsOf(player).Select(WeaponStructViewModel.From)],
        WeaponLevels = [.. playerService.WeaponLevelsOf(player).Select(WeaponLevelStructViewModel.From)],
        LinkLevels = [.. playerService.LinkLevelsOf(player).Select(LinkLevelStructViewModel.From)],
        Parties = [.. player.PartiesWithPower(masterDataProvider).Select(PartyStructViewModel.From)],
        MultiParties = [.. player.MultiPartiesWithPower(masterDataProvider).Select(MultiPartyStructViewModel.From)],
        SupportParties = [SupportPartyStructViewModel.From(player.SupportSlotsWithPower(masterDataProvider))],
        QuestChapters = [.. playerService.QuestChaptersOf(player).Select(QuestChapterStructViewModel.From)],
        Lotteries = [.. player.Lotteries.Select(lottery => LotteryStructViewModel.From(lottery, now, player.Region))],
        Exchanges = [.. player.Exchanges.Select(ExchangeStructViewModel.From)],
        Titles = [.. player.Profile.TitleIds.Select(titleId => new TitleStructViewModel(titleId))],
        BingoMissionSheets = [.. player.BingoSheets.Select(BingoMissionSheetStructViewModel.From)],
        Abysses = [.. playerService.AbyssesOf(player).Select(AbyssStructViewModel.From)],
        AbyssTickets = [.. playerService.AbyssesOf(player).Select(AbyssTicketStructViewModel.From)],
        AbyssCharacters = [.. playerService.AbyssesOf(player).SelectMany(AbyssCharacterStructViewModel.Of)],
        QuestEpisodeTickets = [.. player.EpisodeTickets.Select(QuestEpisodeTicketStructViewModel.From)],
        RankingParties = [.. playerService.RankingPartiesOf(player).Select(RankingPartyStructViewModel.From)],
    };
}
