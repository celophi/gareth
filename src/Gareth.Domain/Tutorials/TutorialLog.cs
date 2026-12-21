namespace Gareth.Domain.Tutorials;

public sealed class TutorialLog(IEnumerable<long> completedIds)
{
    private readonly List<long> _completedIds = [.. completedIds];

    public static TutorialLog Empty => new([]);

    public IReadOnlyList<long> CompletedIds => _completedIds;

    public bool Has(long masterTutorialId) => _completedIds.Contains(masterTutorialId);

    public IReadOnlyList<long> Complete(IEnumerable<long> masterTutorialIds)
    {
        List<long> completed = [.. masterTutorialIds.Distinct().Except(_completedIds)];
        _completedIds.AddRange(completed);

        return completed;
    }
}
