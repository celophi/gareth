using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Players;

public class PlayerLinkLevelTests
{
    private const long ChapterId = 210010001105;
    private const long AvatarIdentity = 600100011101;
    private const long CompanionIdentity = 600100011103;
    private const int Lance = 8;
    private const long WeaponMissionId = 8001010601;
    private const long LinkMissionId = 8001050062;

    private readonly Player _player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private readonly Mock<IEquipmentLotteryService> _equipmentLotteryServiceMock = new();

    public PlayerLinkLevelTests()
    {
        var avatarMasterId = StarterRoster.Avatar(Gender.Male, Defaults.RegisteredAt).MasterCharacterId;
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns((long chapterId) => new QuestChapterMasterInfo(chapterId, 1, 0, 0, 0, 0, 0, 0, 0, 0));
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long id) => new CharacterMasterInfo(id, 3, 0, MasterIdentityId: id == avatarMasterId ? AvatarIdentity : CompanionIdentity));
        _masterDataProviderMock
            .Setup(a => a.LinkLevelsOf(It.IsAny<long>()))
            .Returns((long identityId) => [new(identityId, 1, 0, 101), new(identityId, 2, 1, 102), new(identityId, 3, 3, 103)]);
        _masterDataProviderMock
            .Setup(a => a.WeaponTypeOf(It.IsAny<long>()))
            .Returns(Lance);
        _masterDataProviderMock
            .Setup(a => a.WeaponLevelsOf(Lance))
            .Returns([new(Lance, 1, 0), new(Lance, 2, 1), new(Lance, 3, 10)]);
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId is 101 or 102 ? [new(groupId, groupId, RewardType.Gem, 0, 50)] : []);
        _masterDataProviderMock
            .Setup(a => a.Missions)
            .Returns(
            [
                new(WeaponMissionId, MissionMasterInfo.NormalCategory, MissionTypes.WeaponLevelWeaponType, 0, 2, $"{Lance}", string.Empty, 0, 1, ReleaseWindow.Always),
                new(LinkMissionId, MissionMasterInfo.NormalCategory, MissionTypes.LinkLevel, 0, 1, "2", string.Empty, 0, 1, ReleaseWindow.Always),
            ]);
        _masterDataProviderMock
            .Setup(a => a.FindMission(It.IsAny<long>()))
            .Returns((long id) => _masterDataProviderMock.Object.Missions.FirstOrDefault(mission => mission.MasterMissionId == id));
    }

    [Fact(DisplayName = "Player should list a new link level for each identity among the starter characters")]
    public void Test1()
    {
        When("I list the link levels of a new player");
        var levels = _player.LinkLevels(_masterDataProviderMock.Object);

        Then("I expect the avatar's and the companions' identities, new at level 1");
        levels.Should().Equal(LinkLevel.Fresh(AvatarIdentity), LinkLevel.Fresh(CompanionIdentity));
    }

    [Fact(DisplayName = "Player should give each identity in the party one link exp and each character one weapon exp when a quest is won")]
    public void Test2()
    {
        When("I win a quest with the starter party, the avatar alone with a lance");
        var outcome = FinishQuest(true);

        Then("I expect the avatar's identity at link level 2 with 1 exp, and the avatar marked as levelled up");
        outcome.Bonds.LinkLevels.Should().Equal(new LinkLevel(AvatarIdentity, 1, 2, 0, false));
        outcome.Bonds.LeveledUpIdentityIds.Should().Equal(AvatarIdentity);
        outcome.PartyMembers.Where(member => member.CharacterId.Length > 0).Should().ContainSingle().Which.IsLinkLevelUp.Should().BeTrue();

        Then("I expect one lance exp, reaching lance level 2, and it sent as the weapon exp");
        outcome.Bonds.WeaponLevels.Should().Equal(new WeaponLevel(Lance, 1, 2));
        outcome.Bonds.WeaponExp.Should().Be(1);
        _player.WeaponLevels(_masterDataProviderMock.Object).Should().Contain(new WeaponLevel(Lance, 1, 2));
    }

    [Fact(DisplayName = "Player should give no link or weapon exp when a quest is lost")]
    public void Test3()
    {
        When("I lose a quest");
        var outcome = FinishQuest(false);

        Then("I expect no growth and nobody marked");
        outcome.Bonds.Should().Be(BondGrowth.None);
        outcome.PartyMembers.Should().OnlyContain(member => !member.IsLinkLevelUp);
        _player.StoredLinkLevels.Should().BeEmpty();
    }

    [Fact(DisplayName = "Player should not mark a member whose identity gained exp without a new level")]
    public void Test4()
    {
        Given("a player whose identities reached level 2");
        FinishQuest(true);

        When("I win another quest, short of level 3");
        var outcome = FinishQuest(true);

        Then("I expect the exp counted and nobody marked");
        outcome.Bonds.LinkLevels.Select(level => level.Exp).Should().Equal(2);
        outcome.Bonds.LeveledUpIdentityIds.Should().BeEmpty();
        outcome.PartyMembers.Should().OnlyContain(member => !member.IsLinkLevelUp);
    }

    [Fact(DisplayName = "Player should pay one identity's level rewards on receiving it alone")]
    public void Test5()
    {
        Given("a player whose avatar reached link level 2, and whose companions are at level 1");
        FinishQuest(true);

        When("I receive the avatar's");
        var single = _player.ReceiveLinkLevels(AvatarIdentity, _masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the avatar's two level rewards, and its claim saved");
        single.LinkLevels.Should().Equal(new LinkLevel(AvatarIdentity, 1, 2, 2, false));
        single.Granted.Gems.Should().Be(100);
    }

    [Fact(DisplayName = "Player should pay every remaining level's reward on receiving all link levels")]
    public void Test6()
    {
        Given("a player whose avatar reached link level 2 and was received, and whose companions are at level 1");
        FinishQuest(true);
        _player.ReceiveLinkLevels(AvatarIdentity, _masterDataProviderMock.Object, Defaults.UtcNow);

        When("I receive all");
        var all = _player.ReceiveLinkLevels(null, _masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the companions' level 1 reward, and the claims saved");
        all.LinkLevels.Should().Equal(new LinkLevel(CompanionIdentity, 0, 1, 1, false));
        all.Granted.Gems.Should().Be(150);
        _player.Gems.Should().Be(150);
    }

    [Fact(DisplayName = "Player should send an identity's link level when receiving it with nothing to receive")]
    public void Test7()
    {
        When("I receive the avatar's link level before any quest");
        var receipt = _player.ReceiveLinkLevels(AvatarIdentity, _masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect level 1 with its own reward paid");
        receipt.LinkLevels.Should().Equal(new LinkLevel(AvatarIdentity, 0, 1, 1, false));
        receipt.Granted.Gems.Should().Be(50);
    }

    [Fact(DisplayName = "Player should mark confirmed identities as seen")]
    public void Test8()
    {
        When("the game confirms the avatar's identity");
        var confirmed = _player.ConfirmLinkLevels([AvatarIdentity]);

        Then("I expect it seen in the player's link levels");
        confirmed.Should().Equal(new LinkLevel(AvatarIdentity, 0, 1, 0, true));
        _player.LinkLevels(_masterDataProviderMock.Object)[0].IsConfirmed.Should().BeTrue();
    }

    [Fact(DisplayName = "Player should measure the weapon level and link level missions")]
    public void Test9()
    {
        Given("a player who won a quest");
        FinishQuest(true);

        When("I refresh the missions");
        var missions = _player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the lance at level 2 and one identity at link level 2 or more, both cleared");
        missions.Should().Equal(
            new MissionProgress(WeaponMissionId, 2, MissionStatus.Clear),
            new MissionProgress(LinkMissionId, 1, MissionStatus.Clear));
    }

    #region Helpers

    private QuestFinishOutcome FinishQuest(bool isCleared) =>
        _player.FinishQuest(
            new QuestPlay(ChapterId, isCleared, 1000, [], [], []),
            _masterDataProviderMock.Object,
            _equipmentLotteryServiceMock.Object,
            Defaults.UtcNow);

    #endregion
}
