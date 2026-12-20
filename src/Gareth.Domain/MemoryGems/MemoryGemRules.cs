using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.MemoryGems;

internal sealed class MemoryGemRules(IMasterDataProvider masterDataProvider)
{
    private const string LimitBreakLucreDefine = "MEMORY_GEM_LIMIT_BREAK_REQUIRED_LUCRE_VALUE";

    private const string SellMaxCountDefine = "MEMORY_GEM_SELL_MAX_SELECT_COUNT";

    public int SellMaxCount => (int)masterDataProvider.DefineValueOf(SellMaxCountDefine);

    public int LimitBreakLucre => (int)masterDataProvider.DefineValueOf(LimitBreakLucreDefine);

    public MemoryGemMasterInfo MasterOf(MemoryGemRecord gem) => MasterOf(gem.MasterMemoryGemId);

    public MemoryGemMasterInfo MasterOf(long masterMemoryGemId) =>
        masterDataProvider.FindMemoryGem(masterMemoryGemId)
            ?? throw new GameException(GameErrorType.MasterDataMissing, $"Memory gem {masterMemoryGemId} is not in the game data.");

    public int MaxLevelOf(MemoryGemMasterInfo master, int limitBreakCount) =>
        masterDataProvider.MemoryGemMaxLevelOf(master.Rarity, limitBreakCount);

    public IReadOnlyList<MemoryGemLevelMasterInfo> LevelsOf(MemoryGemMasterInfo master)
    {
        var levels = masterDataProvider.MemoryGemLevelsOf(master.MasterMemoryGemLevelGroupId);

        return levels.Count == 0
            ? throw new GameException(GameErrorType.MasterDataMissing, $"Memory gem level group {master.MasterMemoryGemLevelGroupId} is not in the game data.")
            : levels;
    }

    public long ExpOf(IReadOnlyCollection<Balance> items)
    {
        if (items.Count == 0 || items.Any(item => item.Quantity <= 0 || masterDataProvider.MemoryGemExpItemValueOf(item.MasterId) <= 0))
        {
            throw new GameException(GameErrorType.MemoryGemExpItemsInvalid);
        }

        return items.Sum(item => (long)item.Quantity * masterDataProvider.MemoryGemExpItemValueOf(item.MasterId));
    }

    public int PriceOf(MemoryGemRecord gem)
    {
        var master = MasterOf(gem);

        return masterDataProvider.MemoryGemSellPriceOf(master.Rarity)
            + (LevelsOf(master).FirstOrDefault(level => level.Level == gem.Level)?.Price ?? 0);
    }

    public static int LevelAt(IReadOnlyList<MemoryGemLevelMasterInfo> levels, int exp, int maxLevel) =>
        levels.Where(level => level.Level <= maxLevel && level.RequiredExp <= exp).Select(level => level.Level).DefaultIfEmpty(1).Max();

    public static int ExpCapOf(IReadOnlyList<MemoryGemLevelMasterInfo> levels, int maxLevel) =>
        levels.Where(level => level.Level <= maxLevel).Max(level => level.RequiredExp);

    public static int CostBetween(IReadOnlyList<MemoryGemLevelMasterInfo> levels, int fromExp, int toExp)
    {
        var cost = 0L;

        for (var i = 0; i < levels.Count; i++)
        {
            var start = levels[i].RequiredExp;
            var end = i + 1 < levels.Count ? levels[i + 1].RequiredExp : int.MaxValue;
            var gained = Math.Min(end, toExp) - Math.Max(start, fromExp);
            cost += Math.Max(0, gained) * (long)levels[i].RefineCost;
        }

        return (int)cost;
    }
}
