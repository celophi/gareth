using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Common;

public static class TestMemoryGemMasterData
{
    public const long SeedId = 1030001;
    public const long LeafId = 1030002;
    public const long LucreId = Balances.LucrePointId;

    public const long EpisodeGemId = 4001110001;
    public const long OtherEpisodeGemId = 4001110002;
    public const long MaterialGemId = 4001113001;
    public const long SelfOnlyGemId = 4001010001;
    public const long StarFourMaterialGemId = 4001112001;

    public const int SellMaxCount = 3;

    public static readonly IReadOnlyList<MemoryGemLevelMasterInfo> Levels =
    [
        new(1, 0, 0, 1),
        new(2, 26, 0, 1),
        new(3, 60, 0, 1),
        new(4, 100, 0, 2),
        new(5, 160, 0, 2),
        new(6, 240, 0, 2),
        new(7, 340, 0, 1),
        new(8, 460, 0, 1),
    ];

    public static readonly IReadOnlyList<MemoryGemMasterInfo> Gems =
    [
        new(EpisodeGemId, 3, 1, 0, 0, 0),
        new(OtherEpisodeGemId, 3, 1, 0, 0, 0),
        new(MaterialGemId, 3, 1, MemoryGemMasterInfo.MaterialMemoryGemType, 0, 0),
        new(SelfOnlyGemId, 4, 1, 0, 0, SelfOnlyGemId),
        new(StarFourMaterialGemId, 4, 1, MemoryGemMasterInfo.MaterialMemoryGemType, 0, 0),
    ];

    public static void SetUpMemoryGems(this Mock<IMasterDataProvider> mock)
    {
        mock.Setup(a => a.FindMemoryGem(It.IsAny<long>()))
            .Returns((long id) => Gems.FirstOrDefault(gem => gem.MasterMemoryGemId == id));
        mock.Setup(a => a.MemoryGemLevelsOf(It.IsAny<int>())).Returns((int groupId) => groupId == 1 ? Levels : []);
        mock.Setup(a => a.MemoryGemMaxLevelOf(It.IsAny<int>(), It.IsAny<int>()))
            .Returns((int rarity, int limitBreakCount) => limitBreakCount is >= 0 and <= 4 ? rarity + limitBreakCount + 1 : 0);
        mock.Setup(a => a.MemoryGemSellPriceOf(It.IsAny<int>())).Returns((int rarity) => rarity switch
        {
            2 => 800,
            3 => 900,
            4 => 1000,
            _ => 0,
        });
        mock.Setup(a => a.MemoryGemExpItemValueOf(It.IsAny<long>())).Returns((long id) => id switch
        {
            SeedId => 16,
            LeafId => 80,
            _ => 0,
        });
        mock.Setup(a => a.DefineValueOf(It.IsAny<string>())).Returns((string name) => name switch
        {
            "MEMORY_GEM_LIMIT_BREAK_REQUIRED_LUCRE_VALUE" => 5000,
            "MEMORY_GEM_SELL_MAX_SELECT_COUNT" => SellMaxCount,
            _ => 0,
        });
    }

    internal static MemoryGemDataModel Gem(string memoryGemId, long masterMemoryGemId, int exp = 0, int level = 1, int limitBreakCount = 0) => new()
    {
        MemoryGemId = memoryGemId,
        MasterMemoryGemId = masterMemoryGemId,
        Exp = exp,
        Level = level,
        LimitBreakCount = limitBreakCount,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    internal static BalanceDataModel Balance(long masterId, int quantity) => new() { MasterId = masterId, Quantity = quantity };
}
