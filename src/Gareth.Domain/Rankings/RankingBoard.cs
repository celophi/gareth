namespace Gareth.Domain.Rankings;

public sealed class RankingBoard
{
    public const int PageSize = 100;
    public const int AroundCount = 1;

    private readonly List<RankingEntry> _entries;

    private RankingBoard(List<RankingEntry> entries)
    {
        _entries = entries;
    }

    public IReadOnlyList<RankingEntry> Entries => _entries;

    public static RankingBoard Of(IEnumerable<RankingEntrant> entrants) =>
        new([
            .. entrants
                .OrderByDescending(entrant => entrant.Run.Score.TotalScore)
                .ThenBy(entrant => entrant.Run.AchievedAt)
                .ThenBy(entrant => entrant.UserId)
                .Select((entrant, index) => new RankingEntry(index + 1, entrant)),
        ]);

    public RankingEntry? EntryOf(long userId) => _entries.FirstOrDefault(entry => entry.Entrant.UserId == userId);

    public int RankOf(long userId) => EntryOf(userId)?.Rank ?? 0;

    public IReadOnlyList<RankingEntry> Page(int rankOffset) => [.. _entries.Skip(Math.Max(rankOffset, 0)).Take(PageSize)];

    public IReadOnlyList<RankingEntry> Around(long userId) =>
        EntryOf(userId) is { } own
            ? [.. _entries.Where(entry => entry.Entrant.UserId != userId && Math.Abs(entry.Rank - own.Rank) <= AroundCount)]
            : [];
}
