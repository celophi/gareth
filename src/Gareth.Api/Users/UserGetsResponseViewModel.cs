using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Quests;
using Gareth.Application.Players;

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

    public IReadOnlyList<QuestStatusStructViewModel> QuestStatuses { get; init; } = [];

    public IReadOnlyList<QuestEpisodeTicketStructViewModel> QuestEpisodeTickets { get; init; } = [];

    public IReadOnlyList<StampStructViewModel> Stamps { get; init; } = [];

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

    public static UserGetsResponseViewModel From(PlayerSave save, string? assetHash, DateTimeOffset now)
    {
        var player = save.Player;

        return new()
        {
            Tutorials = [.. player.CompletedTutorialIds.Select(id => new TutorialStructViewModel(id))],
            Characters = [.. player.AllCharacters().Select(character => CharacterStructViewModel.From(player.ViewOf(character)))],
            Items = [.. player.Items.All.Select(ItemStructViewModel.From)],
            Points = [.. player.Points.All.Select(PointStructViewModel.From)],
            Equipments = [.. player.Equipments.Select(EquipmentStructViewModel.From)],
            MemoryGems = [.. player.MemoryGems.Select(MemoryGemStructViewModel.From)],
            Weapons = [.. player.Weapons.Select(WeaponStructViewModel.From)],
            WeaponLevels = [.. save.WeaponLevels.Select(WeaponLevelStructViewModel.From)],
            LinkLevels = [.. save.LinkLevels.Select(LinkLevelStructViewModel.From)],
            Parties = [.. save.Parties.Parties.Select(PartyStructViewModel.From)],
            MultiParties = [.. save.Parties.MultiParties.Select(MultiPartyStructViewModel.From)],
            SupportParties = [SupportPartyStructViewModel.From(save.Parties.SupportSlots)],
            QuestChapters = [.. save.QuestChapters.Select(QuestChapterStructViewModel.From)],
            QuestStatuses = save.Quest is { } quest ? [QuestStatusStructViewModel.From(quest, assetHash)] : [],
            Lotteries = [.. player.Lotteries.Select(lottery => LotteryStructViewModel.From(lottery, now, player.Region))],
            Exchanges = [.. player.Exchanges.Select(ExchangeStructViewModel.From)],
            Titles = [.. player.Profile.TitleIds.Select(titleId => new TitleStructViewModel(titleId))],
            Stamps = [.. player.StampGroupIds.Select(stampGroupId => new StampStructViewModel(stampGroupId))],
            BingoMissionSheets = [.. player.BingoSheets.Select(BingoMissionSheetStructViewModel.From)],
            Abysses = [.. save.Abysses.Select(AbyssStructViewModel.From)],
            AbyssTickets = [.. save.Abysses.Select(AbyssTicketStructViewModel.From)],
            AbyssCharacters = [.. save.Abysses.SelectMany(AbyssCharacterStructViewModel.Of)],
            QuestEpisodeTickets = [.. player.EpisodeTickets.Select(QuestEpisodeTicketStructViewModel.From)],
            RankingParties = [.. save.RankingParties.Select(RankingPartyStructViewModel.From)],
        };
    }
}
