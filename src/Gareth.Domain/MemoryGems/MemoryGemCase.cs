using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.MemoryGems;

public sealed class MemoryGemCase(IEnumerable<MemoryGemRecord> gems, int sequence)
{
    public const string IdPrefix = "m";

    private readonly List<MemoryGemRecord> _gems = [.. gems];

    public static MemoryGemCase Empty => new([], 0);

    public IReadOnlyList<MemoryGemRecord> Gems => _gems;

    public int Sequence { get; private set; } = sequence;

    internal string IdWornBy(string characterId) =>
        _gems.FirstOrDefault(gem => gem.CharacterId.Length > 0 && gem.CharacterId == characterId)?.MemoryGemId ?? string.Empty;

    internal MemoryGemRecord GemOf(string memoryGemId) => _gems[IndexOf(memoryGemId)];

    internal MemoryGemRecord SetLock(string memoryGemId, bool isLocked) => Replace(GemOf(memoryGemId) with { IsLocked = isLocked });

    internal MemoryGemRecord Add(long masterMemoryGemId, DateTimeOffset at)
    {
        Sequence += 1;
        var gem = new MemoryGemRecord($"{IdPrefix}{Sequence:D8}", masterMemoryGemId, 0, 1, 0, string.Empty, false, at);
        _gems.Add(gem);

        return gem;
    }

    internal IReadOnlyList<(MemoryGemRecord Before, MemoryGemRecord After)> ChangeWearers(IReadOnlyList<(string MemoryGemId, string CharacterId)> wearers)
    {
        var before = _gems.ToList();

        foreach (var (memoryGemId, characterId) in wearers)
        {
            if (characterId.Length > 0)
            {
                foreach (var worn in _gems.Where(gem => gem.CharacterId == characterId && gem.MemoryGemId != memoryGemId).ToList())
                {
                    _ = Replace(worn with { CharacterId = string.Empty });
                }
            }

            _ = Replace(GemOf(memoryGemId) with { CharacterId = characterId });
        }

        return [.. before
            .Select(gem => (Before: gem, After: GemOf(gem.MemoryGemId)))
            .Where(pair => pair.After != pair.Before)];
    }

    internal (MemoryGemRecord Before, int Exp, int Level, int LucreCost) PriceRefine(
        string memoryGemId, IReadOnlyCollection<Balance> items, IMasterDataProvider masterDataProvider)
    {
        var rules = new MemoryGemRules(masterDataProvider);
        var before = GemOf(memoryGemId);
        var master = rules.MasterOf(before);
        var levels = rules.LevelsOf(master);
        var maxLevel = rules.MaxLevelOf(master, before.LimitBreakCount);
        var expCap = MemoryGemRules.ExpCapOf(levels, maxLevel);

        if (before.Level >= maxLevel || before.Exp >= expCap)
        {
            throw new GameException(GameErrorType.MemoryGemLevelAtMaximum, $"Memory gem {memoryGemId} is at level {before.Level} of {maxLevel}.");
        }

        var exp = (int)Math.Min(expCap, before.Exp + rules.ExpOf(items));

        return (before, exp, MemoryGemRules.LevelAt(levels, exp, maxLevel), MemoryGemRules.CostBetween(levels, before.Exp, exp));
    }

    internal MemoryGemRecord Refine(MemoryGemRecord before, int exp, int level) => Replace(before with { Exp = exp, Level = level });

    internal (MemoryGemRecord Before, IReadOnlyList<MemoryGemRecord> Materials, int LucreCost) PriceLimitBreak(
        string memoryGemId, IReadOnlyCollection<string> materialIds, IMasterDataProvider masterDataProvider)
    {
        var rules = new MemoryGemRules(masterDataProvider);
        var before = GemOf(memoryGemId);
        var master = rules.MasterOf(before);
        List<MemoryGemRecord> materials = [.. materialIds.Distinct().Select(GemOf)];

        if (materials.Count == 0 || materials.Count != materialIds.Count || materials.Any(material => material.MemoryGemId == memoryGemId))
        {
            throw new GameException(GameErrorType.MemoryGemMaterialsInvalid, $"Memory gem {memoryGemId} needs other memory gems, each named once.");
        }

        if (rules.MaxLevelOf(master, before.LimitBreakCount + 1) == 0)
        {
            throw new GameException(GameErrorType.MemoryGemLimitBreakAtMaximum, $"Memory gem {memoryGemId} has {before.LimitBreakCount} limit breaks.");
        }

        if (rules.MaxLevelOf(master, before.LimitBreakCount + materials.Count) == 0)
        {
            throw new GameException(
                GameErrorType.MemoryGemMaterialsInvalid,
                $"Memory gem {memoryGemId} has {before.LimitBreakCount} limit breaks and cannot take {materials.Count} more.");
        }

        RefuseLockedOrWorn(materials);

        if (materials.FirstOrDefault(material => !master.CanEat(rules.MasterOf(material))) is { } wrong)
        {
            throw new GameException(
                GameErrorType.MemoryGemMaterialsInvalid,
                $"Memory gem {wrong.MemoryGemId} ({wrong.MasterMemoryGemId}) cannot limit break memory gem {before.MasterMemoryGemId}.");
        }

        return (before, materials, rules.LimitBreakLucre * materials.Count);
    }

    internal MemoryGemRecord LimitBreak(MemoryGemRecord before, IReadOnlyList<MemoryGemRecord> materials)
    {
        _ = _gems.RemoveAll(materials.Contains);

        return Replace(before with { LimitBreakCount = before.LimitBreakCount + materials.Count });
    }

    internal (IReadOnlyList<MemoryGemRecord> Sold, int Lucre) Sell(IReadOnlyCollection<string> memoryGemIds, IMasterDataProvider masterDataProvider)
    {
        var rules = new MemoryGemRules(masterDataProvider);
        List<MemoryGemRecord> sold = [.. memoryGemIds.Distinct().Select(GemOf)];

        if (sold.Count > rules.SellMaxCount)
        {
            throw new GameException(
                GameErrorType.MemoryGemSelectionTooLarge, $"{sold.Count} memory gems were chosen; at most {rules.SellMaxCount} can be sold at once.");
        }

        RefuseLockedOrWorn(sold);
        var lucre = sold.Sum(rules.PriceOf);
        _ = _gems.RemoveAll(sold.Contains);

        return (sold, lucre);
    }

    private static void RefuseLockedOrWorn(IReadOnlyList<MemoryGemRecord> gems)
    {
        if (gems.FirstOrDefault(gem => gem.IsLocked) is { } locked)
        {
            throw new GameException(GameErrorType.MemoryGemLocked, $"Memory gem {locked.MemoryGemId} is locked.");
        }

        if (gems.FirstOrDefault(gem => gem.IsWorn) is { } worn)
        {
            throw new GameException(GameErrorType.MemoryGemWorn, $"Character {worn.CharacterId} wears memory gem {worn.MemoryGemId}.");
        }
    }

    private MemoryGemRecord Replace(MemoryGemRecord after)
    {
        _gems[IndexOf(after.MemoryGemId)] = after;

        return after;
    }

    private int IndexOf(string memoryGemId)
    {
        var index = _gems.FindIndex(gem => gem.MemoryGemId == memoryGemId);

        return index >= 0
            ? index
            : throw new GameException(GameErrorType.MemoryGemNotFound, $"The player has no memory gem {memoryGemId}.");
    }
}
