using Gareth.Domain.Providers;

namespace Gareth.Api.Tests.Common;

public static class TestPowerMasterData
{
    public const long AvatarMasterCharacterId = 600211101001;
    public const long CompanionMasterCharacterId = 600210305001;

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
}
