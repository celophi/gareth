using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Common;

public static class TestEquipmentMasterData
{
    public const long SmallStoneId = 1050001;
    public const long MediumStoneId = 1050002;
    public const long LargeStoneId = 1050003;
    public const long LucreId = Balances.LucrePointId;

    public static readonly IReadOnlyList<EquipmentLevelMasterInfo> Levels =
    [
        new(1, 0, false, 0, 1),
        new(2, 145, false, 100, 2),
        new(3, 245, false, 220, 3),
        new(4, 360, true, 360, 4),
        new(5, 490, false, 520, 5),
        new(6, 640, false, 710, 7),
        new(7, 805, false, 930, 10),
        new(8, 990, true, 1190, 12),
        new(9, 1195, false, 1500, 15),
    ];

    public static void SetUpEquipmentLevels(this Mock<IMasterDataProvider> mock)
    {
        mock.Setup(a => a.EquipmentLevels).Returns(Levels);
        mock.Setup(a => a.EquipmentExpItems).Returns([new(SmallStoneId, 10), new(MediumStoneId, 50), new(LargeStoneId, 100)]);
        mock.Setup(a => a.FindEquipmentSellPrice(It.IsAny<int>())).Returns((int rarity) => rarity switch
        {
            1 => new EquipmentSellPriceMasterInfo(1, 100, 30),
            2 => new EquipmentSellPriceMasterInfo(2, 200, 60),
            _ => null,
        });
        mock.Setup(a => a.DefineValueOf(It.IsAny<string>())).Returns((string name) => name switch
        {
            "equipment.max_level_rarity_1" => 4,
            "equipment.max_level_rarity_2" => 8,
            "EQUIPMENT_MAX_SUBOPTION_COUNT" => 4,
            "EQUIPMENT_SELL_GAIN_EXP_RATIO" => 8000,
            _ => 0,
        });
    }

    internal static BalanceDataModel Balance(long masterId, int quantity) => new() { MasterId = masterId, Quantity = quantity };
}
