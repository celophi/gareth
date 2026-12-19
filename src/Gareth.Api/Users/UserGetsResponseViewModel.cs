using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Players;
using Gareth.Domain.Players;

namespace Gareth.Api.Users;

public sealed record UserGetsResponseViewModel
{
    public int Code { get; init; }

    public IReadOnlyList<ItemStructViewModel> Items { get; init; } = [];

    public IReadOnlyList<CharacterStructViewModel> Characters { get; init; } = [];

    public IReadOnlyList<object> MemoryGems { get; init; } = [];

    public IReadOnlyList<EquipmentStructViewModel> Equipments { get; init; } = [];

    public IReadOnlyList<object> MultiParties { get; init; } = [];

    public IReadOnlyList<PartyStructViewModel> Parties { get; init; } = [];

    public IReadOnlyList<PointStructViewModel> Points { get; init; } = [];

    public IReadOnlyList<object> SupportParties { get; init; } = [];

    public IReadOnlyList<object> Costumes { get; init; } = [];

    public IReadOnlyList<WeaponStructViewModel> Weapons { get; init; } = [];

    public IReadOnlyList<WeaponLevelStructViewModel> WeaponLevels { get; init; } = [];

    public IReadOnlyList<object> LinkLevels { get; init; } = [];

    public IReadOnlyList<QuestChapterStructViewModel> QuestChapters { get; init; } = [];

    public IReadOnlyList<object> QuestStatuses { get; init; } = [];

    public IReadOnlyList<object> QuestEpisodeTickets { get; init; } = [];

    public IReadOnlyList<object> Stamps { get; init; } = [];

    public IReadOnlyList<object> Titles { get; init; } = [];

    public IReadOnlyList<TutorialStructViewModel> Tutorials { get; init; } = [];

    public IReadOnlyList<ExchangeStructViewModel> Exchanges { get; init; } = [];

    public IReadOnlyList<LotteryStructViewModel> Lotteries { get; init; } = [];

    public IReadOnlyList<object> BingoMissionSheets { get; init; } = [];

    public IReadOnlyList<object> RankingParties { get; init; } = [];

    public IReadOnlyList<object> Abysses { get; init; } = [];

    public IReadOnlyList<object> AbyssTickets { get; init; } = [];

    public IReadOnlyList<object> AbyssCharacters { get; init; } = [];

    public IReadOnlyList<object> Tokens { get; init; } = [];

    public static UserGetsResponseViewModel From(Player player, IPlayerService playerService, DateTimeOffset now) => new()
    {
        Tutorials = [.. player.CompletedTutorialIds.Select(id => new TutorialStructViewModel(id))],
        Characters = [.. player.AllCharacters().Select(character => CharacterStructViewModel.From(character, player.EquipmentIdsOf(character.CharacterId)))],
        Items = [.. player.Items.All.Select(ItemStructViewModel.From)],
        Points = [.. player.Points.All.Select(PointStructViewModel.From)],
        Equipments = [.. player.Equipments.Select(EquipmentStructViewModel.From)],
        Weapons = [.. playerService.WeaponsOf(player).Select(w => new WeaponStructViewModel(w.MasterWeaponId, w.RegisteredAt.ToUnixTimeSeconds()))],
        WeaponLevels = [.. playerService.WeaponLevelsOf(player).Select(level => new WeaponLevelStructViewModel(level.WeaponType, level.Exp, level.Level))],
        Parties = [.. player.PartiesOrStarter().Select(PartyStructViewModel.From)],
        QuestChapters = [.. playerService.QuestChaptersOf(player).Select(QuestChapterStructViewModel.From)],
        Lotteries = [.. player.Lotteries.Select(lottery => LotteryStructViewModel.From(lottery, now, player.Region))],
        Exchanges = [.. player.Exchanges.Select(ExchangeStructViewModel.From)],
    };
}
