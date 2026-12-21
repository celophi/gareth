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

public class PlayerLotteryPointsTests
{
    private const long TradePointItemId = 1090001;
    private const long OtherTradePointItemId = 1090002;
    private const long ExchangeGroupId = 420034000023;
    private const long ExchangePointId = 401020013;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    private List<LotteryPointItemMasterInfo> _pointItems =
    [
        new(TradePointItemId, 6001000101, 10000, 1, ExchangeGroupId, ReleaseWindow.Always),
        new(OtherTradePointItemId, 6001000102, 10000, 1, ExchangeGroupId, ReleaseWindow.Never),
    ];

    public PlayerLotteryPointsTests()
    {
        _masterDataProviderMock
            .Setup(a => a.LotteryPointItems)
            .Returns(() => _pointItems);
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(ExchangeGroupId))
            .Returns([new QuestRewardMasterInfo(415034002301, ExchangeGroupId, QuestRewardMasterInfo.PointRewardType, ExchangePointId, 1)]);
    }

    [Fact(DisplayName = "Player should turn the trade points of a closed banner into exchange points, and keep those of a running banner")]
    public void Test1()
    {
        Given("a player with 30 trade points of a closed banner and 10 of a running one");
        var player = PlayerWith(new Balance(TradePointItemId, 30), new Balance(OtherTradePointItemId, 10));

        When("the player closes the trade points");
        var closed = player.CloseLotteryPoints(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the closed banner's points at zero, 30 exchange points, and the running banner's points kept");
        closed.Items.Should().Equal(new Balance(TradePointItemId, 0));
        closed.Points.Should().Equal(new Balance(ExchangePointId, 30));
        player.Items.Of(TradePointItemId).Quantity.Should().Be(0);
        player.Items.Of(OtherTradePointItemId).Quantity.Should().Be(10);
        player.Points.Of(ExchangePointId).Quantity.Should().Be(30);
    }

    [Fact(DisplayName = "Player should close nothing when no trade points are held")]
    public void Test2()
    {
        When("a player with no trade points closes them");
        var player = PlayerWith();
        var closed = player.CloseLotteryPoints(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect nothing closed");
        closed.Items.Should().BeEmpty();
        closed.Points.Should().BeEmpty();
    }

    [Fact(DisplayName = "Player should keep trade points whose banner never closes")]
    public void Test3()
    {
        Given("a trade point item with no auto exchange");
        _pointItems = [new(TradePointItemId, 6001000101, 10000)];
        var player = PlayerWith(new Balance(TradePointItemId, 30));

        When("the player closes the trade points");
        var closed = player.CloseLotteryPoints(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the trade points kept");
        closed.Items.Should().BeEmpty();
        player.Items.Of(TradePointItemId).Quantity.Should().Be(30);
    }

    #region Helpers

    private static Player PlayerWith(params Balance[] items) =>
        Player.Reconstitute(
            AccountNumber.From(Defaults.AccountNumber), PlayerProfile.Unnamed, TutorialLog.Empty, GameRegion.Americas, UserRank.Starting, Defaults.RegisteredAt,
            new Wallet(0, items, []), Armory.Empty, Roster.Empty, PartyBook.Starter, QuestLog.Empty,
            StaminaBars.Full, GiftBox.Empty, new LotteryBook([]), ExchangeLedger.Empty, LoginBonusCalendar.Empty, MemoryGemCase.Empty, MissionLog.Empty);

    #endregion
}
