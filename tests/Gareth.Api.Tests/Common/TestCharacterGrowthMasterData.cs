using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Common;

public static class TestCharacterGrowthMasterData
{
    public const long LucreId = Balances.LucrePointId;
    public const long AwakeOrbId = 1070001;
    public const long SerumId = 1120001;
    public const long RabiCoinId = 401060032;

    public const long TargetMasterId = 600210201001;

    public const long TargetIdentityId = 600100010201;
    public const long OtherMasterId = 600210301001;
    public const long TiedTargetMasterId = 600210201002;
    public const long AnyAttributeMaterialMasterId = 600270019001;
    public const long OtherAttributeMaterialMasterId = 600270019002;
    public const long TiedMaterialMasterId = 600270019006;
    public const long StarFourMasterId = 600210401001;
    public const long StarFiveMasterId = 600210501001;

    public const long SerumLotteryGroupId = 2;
    public const long CoinLotteryGroupId = 3;

    public const int SellMaxCount = 3;

    public static readonly IReadOnlyList<CharacterMasterInfo> Characters =
    [
        new(TargetMasterId, 3, 3201000021, MasterIdentityId: TargetIdentityId) { Attribute = 2, MasterSellItemLotteryGroupId2 = SerumLotteryGroupId },
        new(OtherMasterId, 3, 3201000021) { Attribute = 4 },
        new(TiedTargetMasterId, 3, 3201000021) { Attribute = 2, LimitbreakMaterialCharacterId = TiedMaterialMasterId },
        new(AnyAttributeMaterialMasterId, 3, 0) { CharacterType = CharacterMasterInfo.LimitBreakMaterialType, Attribute = CharacterMasterInfo.AnyAttribute },
        new(OtherAttributeMaterialMasterId, 3, 0) { CharacterType = CharacterMasterInfo.LimitBreakMaterialType, Attribute = 4 },
        new(TiedMaterialMasterId, 3, 0)
        {
            CharacterType = CharacterMasterInfo.LimitBreakMaterialType, Attribute = CharacterMasterInfo.AnyAttribute, LimitbreakTargetCharacterId = 600210507001,
        },
        new(StarFourMasterId, 4, 3201000021) { Attribute = 1, MasterSellItemLotteryGroupId1 = CoinLotteryGroupId },
        new(StarFiveMasterId, 5, 3201000021) { Attribute = 1 },
    ];

    public static void SetUpCharacterGrowth(this Mock<IMasterDataProvider> mock)
    {
        mock.Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long id) => Characters.FirstOrDefault(character => character.MasterCharacterId == id) ?? new CharacterMasterInfo(id, 3, 0));
        mock.Setup(a => a.CharacterSellPriceOf(It.IsAny<int>())).Returns((int rarity) => rarity switch
        {
            1 or 2 => 800,
            3 => 900,
            4 => 1000,
            5 => 1100,
            6 => 1200,
            _ => 0,
        });
        mock.Setup(a => a.SellItemLotteryOf(It.IsAny<long>())).Returns((long groupId) => groupId switch
        {
            SerumLotteryGroupId => [new(410010010101, 2000), new(410010010201, 8000)],
            CoinLotteryGroupId => [new(410010030101, 10000)],
            _ => [],
        });
        mock.Setup(a => a.FindReward(It.IsAny<long>())).Returns((long id) => id switch
        {
            410010010101 => new QuestRewardMasterInfo(id, 0, RewardType.Item, SerumId, 1),
            410010010201 => new QuestRewardMasterInfo(id, 0, RewardType.Item, 1120002, 1),
            410010030101 => new QuestRewardMasterInfo(id, 0, RewardType.Point, RabiCoinId, 1),
            _ => null,
        });
        mock.Setup(a => a.DefineValueOf(It.IsAny<string>())).Returns((string name) => name switch
        {
            "CHARACTER_LIMIT_BREAK_REQUIRED_LUCRE_VALUE" => 5000,
            "CHARACTER_EVOLVE_REQUIRED_LUCRE_VALUE" => 5000,
            "CHARACTER_AWAKE_REQUIRED_LUCRE_VALUE" => 300_000,
            "CHARACTER_AWAKE_ITEM_ID" => AwakeOrbId,
            "CHARACTER_AWAKE_REQUIRED_ITEM_VALUE" => 100,
            "CHARACTER_SELL_MAX_SELECT_COUNT" => SellMaxCount,
            "character.max_limit_break" => 6,
            "character.max_rarity" => 5,
            "character.awake_rarity" => 6,
            "character.evolvematerial.max_rarity" => 4,
            "character.max_limit_break_up_level" => 4,
            "character.max_level_rarity_1" => 15,
            "character.max_level_rarity_2" => 30,
            "character.max_level_rarity_3" => 50,
            "character.max_level_rarity_4" => 70,
            "character.max_level_rarity_5" => 75,
            "character.max_level_rarity_6" => 100,
            _ => 0,
        });
    }

    internal static CharacterDataModel Character(string characterId, long masterCharacterId, int rarity = 3, int level = 1, int limitBreakCount = 0) => new()
    {
        CharacterId = characterId,
        MasterCharacterId = masterCharacterId,
        Rarity = rarity,
        Level = level,
        LimitBreakCount = limitBreakCount,
        MasterWeaponId = 3201000021,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    internal static BalanceDataModel Balance(long masterId, int quantity) => new() { MasterId = masterId, Quantity = quantity };
}
