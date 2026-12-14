using Gareth.Domain.Players;

namespace Gareth.Api.Users;

public record UserGetsResponseViewModel
{
    public int Code { get; init; }

    public IReadOnlyList<object> Items { get; init; } = [];

    public IReadOnlyList<object> Characters { get; init; } = [];

    public IReadOnlyList<object> MemoryGems { get; init; } = [];

    public IReadOnlyList<object> Equipments { get; init; } = [];

    public IReadOnlyList<object> MultiParties { get; init; } = [];

    public IReadOnlyList<object> Parties { get; init; } = [];

    public IReadOnlyList<object> Points { get; init; } = [];

    public IReadOnlyList<object> SupportParties { get; init; } = [];

    public IReadOnlyList<object> Costumes { get; init; } = [];

    public IReadOnlyList<object> Weapons { get; init; } = [];

    public IReadOnlyList<object> WeaponLevels { get; init; } = [];

    public IReadOnlyList<object> LinkLevels { get; init; } = [];

    public IReadOnlyList<object> QuestChapters { get; init; } = [];

    public IReadOnlyList<object> QuestStatuses { get; init; } = [];

    public IReadOnlyList<object> QuestEpisodeTickets { get; init; } = [];

    public IReadOnlyList<object> Stamps { get; init; } = [];

    public IReadOnlyList<object> Titles { get; init; } = [];

    public IReadOnlyList<TutorialViewModel> Tutorials { get; init; } = [];

    public IReadOnlyList<object> Exchanges { get; init; } = [];

    public IReadOnlyList<object> Lotteries { get; init; } = [];

    public IReadOnlyList<object> BingoMissionSheets { get; init; } = [];

    public IReadOnlyList<object> RankingParties { get; init; } = [];

    public IReadOnlyList<object> Abysses { get; init; } = [];

    public IReadOnlyList<object> AbyssTickets { get; init; } = [];

    public IReadOnlyList<object> AbyssCharacters { get; init; } = [];

    public IReadOnlyList<object> Tokens { get; init; } = [];

    public static UserGetsResponseViewModel From(Player player) => new()
    {
        Tutorials = [.. player.CompletedTutorialIds.Select(id => new TutorialViewModel(id))],
    };
}
