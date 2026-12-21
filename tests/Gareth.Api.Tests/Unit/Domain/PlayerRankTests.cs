using Gareth.Api.Tests.Common;
using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Exchanges;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.LoginBonuses;
using Gareth.Domain.Lotteries;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Missions;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;
using Gareth.Domain.Tutorials;

namespace Gareth.Api.Tests.Unit.Domain;

public class PlayerRankTests
{
    private const long ChapterId = 210010001105;

    private readonly Player _player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private readonly Mock<IEquipmentLotteryService> _equipmentLotteryServiceMock = new();
    private int _rewardUserExp = 3;

    public PlayerRankTests()
    {
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns((long chapterId) => new QuestChapterMasterInfo(chapterId, 1, 0, _rewardUserExp, 0, 0, 0, 0, 0, 0));
        _masterDataProviderMock
            .Setup(a => a.QuestMissionsOf(It.IsAny<int>()))
            .Returns(Array.Empty<QuestMissionMasterInfo>());
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns([]);
        _masterDataProviderMock
            .Setup(a => a.TreasureChestsOf(It.IsAny<long>()))
            .Returns([]);
        _masterDataProviderMock
            .Setup(a => a.UserLevelExp)
            .Returns([0, 3, 6, 10]);
    }

    [Theory(DisplayName = "Player should add a won quest's user exp to the rank and raise the level when")]
    [InlineData("one clear reaches level 2", 1, 3, 2)]
    [InlineData("two clears reach level 3", 2, 6, 3)]
    [InlineData("three clears stay short of level 4", 3, 9, 3)]
    public void Test1(string _, int clears, long expectedExp, int expectedLevel)
    {
        When("I clear a quest worth 3 user exp that many times");
        QuestFinishOutcome? outcome = null;
        for (var clear = 0; clear < clears; clear++)
        {
            outcome = FinishQuest(true);
        }

        Then("I expect the rank's exp to be the running total and its level to follow it");
        _player.Rank.Should().Be(new UserRank(expectedExp, expectedLevel));
        outcome!.UserExp.Should().Be(3);
        outcome.Player.StatusAt(Defaults.UtcNow, _masterDataProviderMock.Object).Rank.Should().Be(new UserRank(expectedExp, expectedLevel));
    }

    [Fact(DisplayName = "Player should give no user exp for a lost quest")]
    public void Test2()
    {
        When("I lose the quest");
        var outcome = FinishQuest(false);

        Then("I expect the starting rank and no user exp");
        _player.Rank.Should().Be(UserRank.Starting);
        outcome.UserExp.Should().Be(0);
    }

    [Fact(DisplayName = "Player should stop the rank at the top level's exp")]
    public void Test3()
    {
        Given("a quest worth more user exp than the top level needs");
        _rewardUserExp = 50;

        When("I clear it");
        FinishQuest(true);

        Then("I expect the top level and its exp");
        _player.Rank.Should().Be(new UserRank(10, 4));
    }

    [Fact(DisplayName = "Player should keep the rank when the game data has no user levels")]
    public void Test4()
    {
        Given("no user levels in the game data");
        _masterDataProviderMock.Setup(a => a.UserLevelExp).Returns([]);

        When("I clear a quest");
        FinishQuest(true);

        Then("I expect the starting rank");
        _player.Rank.Should().Be(UserRank.Starting);
    }

    [Fact(DisplayName = "Player should fill both staminas to the new rank's most when the rank goes up, and keep stamina above it")]
    public void Test5()
    {
        Given("ranks 1 and 2 with 20 and 28 stamina, 25 and 35 event stamina, and a quest worth one level");
        _masterDataProviderMock
            .Setup(a => a.MaxStaminaOf(It.IsAny<int>(), It.IsAny<bool>()))
            .Returns((int rankLevel, bool isEvent) => (rankLevel, isEvent) switch
            {
                (1, false) => 20,
                (1, true) => 25,
                (_, false) => 28,
                _ => 35,
            });
        _masterDataProviderMock.Setup(a => a.DefineValueOf(It.IsAny<string>())).Returns(300);
        var player = Player.Reconstitute(
            AccountNumber.From(Defaults.AccountNumber), PlayerProfile.Unnamed, TutorialLog.Empty, GameRegion.Americas, UserRank.Starting, Defaults.RegisteredAt,
            Wallet.Empty, Armory.Empty, Roster.Empty, PartyBook.Starter, QuestLog.Empty,
            new StaminaBars(new StaminaGauge(4, Defaults.UtcNow), new StaminaGauge(90, Defaults.UtcNow)), GiftBox.Empty, new LotteryBook([]), ExchangeLedger.Empty, LoginBonusCalendar.Empty, MemoryGemCase.Empty, MissionLog.Empty);

        When("I clear it");
        player.FinishQuest(new QuestPlay(ChapterId, true, 1000, [], [], []), _masterDataProviderMock.Object, _equipmentLotteryServiceMock.Object, Defaults.UtcNow);

        Then("I expect 28 stamina, and the 90 event stamina kept");
        var status = player.StatusAt(Defaults.UtcNow, _masterDataProviderMock.Object);
        status.Stamina.Should().Be(new Stamina(28, 28, Defaults.UtcNow));
        status.EventStamina.Should().Be(new Stamina(90, 35, Defaults.UtcNow));
    }

    #region Helpers

    private QuestFinishOutcome FinishQuest(bool isCleared) =>
        _player.FinishQuest(
            new QuestPlay(ChapterId, isCleared, 1000, [], [], []),
            _masterDataProviderMock.Object,
            _equipmentLotteryServiceMock.Object,
            Defaults.RegisteredAt);

    #endregion
}
