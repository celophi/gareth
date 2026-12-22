using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Friends;

public sealed class HelperLog(IEnumerable<HelperUse> uses)
{
    public const int MaxHelpersPerQuest = 3;

    private readonly List<HelperUse> _uses = [.. uses];

    public static HelperLog Empty => new([]);

    public IReadOnlyList<HelperUse> Uses => _uses;

    public int UsesOf(AccountNumber friend, DateTimeOffset now, GameRegion region) =>
        _uses.FirstOrDefault(use => use.Friend == friend) is { } use && region.GameDateOf(use.LastUsedAt) == region.GameDateOf(now)
            ? use.Count
            : 0;

    public void Record(IEnumerable<AccountNumber> friends, DateTimeOffset now, GameRegion region)
    {
        var used = friends.Distinct().Take(MaxHelpersPerQuest).Select(friend => new HelperUse(friend, UsesOf(friend, now, region) + 1, now)).ToList();
        if (used.Count == 0)
        {
            return;
        }

        _uses.RemoveAll(use => region.GameDateOf(use.LastUsedAt) != region.GameDateOf(now) || used.Exists(fresh => fresh.Friend == use.Friend));
        _uses.AddRange(used);
    }
}
