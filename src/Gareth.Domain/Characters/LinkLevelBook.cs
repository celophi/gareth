using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Characters;

public sealed class LinkLevelBook(IEnumerable<LinkLevel> levels)
{
    private readonly Dictionary<long, LinkLevel> _levels = levels.ToDictionary(level => level.MasterIdentityId);

    public static LinkLevelBook Empty => new([]);

    public IReadOnlyList<LinkLevel> Stored => [.. _levels.Values.OrderBy(level => level.MasterIdentityId)];

    internal IReadOnlyList<LinkLevel> All(IEnumerable<long> ownedIdentityIds, IMasterDataProvider masterDataProvider) =>
        [.. ownedIdentityIds
            .Where(identityId => masterDataProvider.LinkLevelsOf(identityId).Count > 0)
            .Union(_levels.Keys)
            .Order()
            .Select(LevelOf)];

    internal IReadOnlyList<LinkLevel> Gain(IEnumerable<long> identityIds, int exp, IMasterDataProvider masterDataProvider)
    {
        List<LinkLevel> gained = [];
        foreach (var identityId in identityIds.Distinct())
        {
            var table = masterDataProvider.LinkLevelsOf(identityId);
            if (table.Count == 0 || exp <= 0)
            {
                continue;
            }

            var before = LevelOf(identityId);
            var totalExp = Math.Min(before.Exp + exp, table[^1].RequiredExp);
            gained.Add(Save(before with { Exp = totalExp, Level = LevelReachedWith(totalExp, table) }));
        }

        return gained;
    }

    internal LinkLevelClaim Receive(IEnumerable<long> identityIds, IMasterDataProvider masterDataProvider)
    {
        List<LinkLevel> received = [];
        List<long> rewardGroupIds = [];
        foreach (var level in identityIds.Distinct().Select(LevelOf).Where(level => level.HasRewardToReceive))
        {
            rewardGroupIds.AddRange(masterDataProvider.LinkLevelsOf(level.MasterIdentityId)
                .Where(row => row.Level > level.ReceivedLevel && row.Level <= level.Level)
                .Select(row => row.MasterRewardGroupId));
            received.Add(Save(level with { ReceivedLevel = level.Level }));
        }

        return new LinkLevelClaim(received, rewardGroupIds);
    }

    internal IReadOnlyList<LinkLevel> Confirm(IEnumerable<long> identityIds) =>
        [.. identityIds.Distinct().Select(identityId => Save(LevelOf(identityId) with { IsConfirmed = true }))];

    private LinkLevel LevelOf(long identityId) =>
        _levels.TryGetValue(identityId, out var level) ? level : LinkLevel.Fresh(identityId);

    private static int LevelReachedWith(int exp, IReadOnlyList<LinkLevelMasterInfo> table) =>
        table.LastOrDefault(row => row.RequiredExp <= exp)?.Level ?? 1;

    private LinkLevel Save(LinkLevel level)
    {
        _levels[level.MasterIdentityId] = level;

        return level;
    }
}
