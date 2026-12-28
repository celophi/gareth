namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    MemoryGemMasterInfo? FindMemoryGem(long masterMemoryGemId);

    IReadOnlyList<MemoryGemLevelMasterInfo> MemoryGemLevelsOf(int masterMemoryGemLevelGroupId);

    int MemoryGemMaxLevelOf(int rarity, int limitBreakCount);

    int MemoryGemSellPriceOf(int rarity);

    int MemoryGemExpItemValueOf(long masterItemId);
}
