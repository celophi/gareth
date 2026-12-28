using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Common;

public static class TestPowerMasterData
{
    public const long AvatarMasterCharacterId = 600211101001;
    public const long CompanionMasterCharacterId = 600210305001;

    private const long GemId = 4001110001;
    private const long GemStatusId = 4002110001;
    private const int GemRarity = 3;
    private const long RingId = 3001005101;
    private const int RingType = 5;
    private const long RingMainOptionId = 3004050101;
    private const int RingStatusGroupId = 302;
    private const int HpStatus = 1;
    private const int RatioValue = 2;

    public static void SetUpPower(this Mock<IMasterDataProvider> mock, long masterCharacterId, int hp)
    {
        mock.Setup(a => a.GetCharacter(masterCharacterId)).Returns(new CharacterMasterInfo(masterCharacterId, 1, 0) { MasterCharacterStatusId = masterCharacterId });
        mock.SetUpStatus(masterCharacterId, hp);
    }

    public static void SetUpStatus(this Mock<IMasterDataProvider> mock, long masterCharacterStatusId, int hp)
    {
        var stats = new CombatStats(hp, 0, 0, 0, 0, 0, 0);
        mock.Setup(a => a.FindCharacterStatus(masterCharacterStatusId)).Returns(new CharacterStatusMasterInfo(masterCharacterStatusId, stats, stats, stats));
        mock.Setup(a => a.DefineValueOf(Defines.PartyHpCoefficient)).Returns(10_000);
    }

    public static void SetUpWornPower(this Mock<IMasterDataProvider> mock, int gemHp, int ringRatio)
    {
        var gemStats = new CombatStats(gemHp, 0, 0, 0, 0, 0, 0);
        mock.Setup(a => a.FindMemoryGem(GemId)).Returns(new MemoryGemMasterInfo(GemId, GemRarity, 1, 0, 0, 0) { MasterMemoryGemStatusId = GemStatusId });
        mock.Setup(a => a.FindMemoryGemStatus(GemStatusId)).Returns(new MemoryGemStatusMasterInfo(GemStatusId, gemStats, gemStats));
        mock.Setup(a => a.MemoryGemMaxLevelOf(GemRarity, It.IsAny<int>())).Returns(50);
        mock.Setup(a => a.FindEquipment(RingId)).Returns(new EquipmentMasterInfo(RingId, RingType));
        mock.Setup(a => a.FindEquipmentMainOption(RingMainOptionId))
            .Returns(new EquipmentMainOptionMasterInfo(RingMainOptionId, HpStatus, RatioValue, false) { MainOptionStatusGroupId = RingStatusGroupId });
        mock.Setup(a => a.FindEquipmentMainOptionStatus(RingStatusGroupId, It.IsAny<int>())).Returns(ringRatio);
    }

    internal static MemoryGemDataModel GemOf(string characterId) =>
        new() { MemoryGemId = $"gem-{characterId}", MasterMemoryGemId = GemId, CharacterId = characterId };

    internal static EquipmentDataModel RingOf(string characterId) =>
        new() { EquipmentId = $"ring-{characterId}", MasterEquipmentId = RingId, MasterEquipmentMainOptionId = RingMainOptionId, CharacterId = characterId };
}
