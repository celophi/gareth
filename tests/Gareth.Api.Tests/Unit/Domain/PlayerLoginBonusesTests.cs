using Gareth.Api.Tests.Common;
using Gareth.Domain.Inventories;
using Gareth.Domain.LoginBonuses;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Domain;

public class PlayerLoginBonusesTests
{
    private const long TicketId = 1080002;
    private const long FirstDayGroupId = 420051000006;
    private const long LaterDayGroupId = 420051000007;
    private const long TicketLotteryId = 6002300101;
    private const long EverydayLucreGroupId = 420050000001;
    private const long EverydayGemGroupId = 420050000004;
    private const long LucrePointId = 401010001;
    private const long ComebackLoginBonusId = 51000030001;
    private const long ComebackGroupId = 420053000001;

    private readonly Player _player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private readonly Mock<IRandomProvider> _randomProviderMock = new();

    private List<LoginBonusContentMasterInfo> _contents =
    [
        new(Player.BeginnerLoginBonusId, 1, FirstDayGroupId),
        new(Player.BeginnerLoginBonusId, 2, LaterDayGroupId),
        new(Player.BeginnerLoginBonusId, 3, LaterDayGroupId),
    ];

    private List<LoginBonusContentMasterInfo> _everydayContents = [];

    private readonly List<LoginBonusContentMasterInfo> _comebackContents =
    [
        new(ComebackLoginBonusId, 1, ComebackGroupId),
        new(ComebackLoginBonusId, 2, ComebackGroupId),
    ];

    private List<LoginBonusMasterInfo> _loginBonuses =
    [
        new(Player.BeginnerLoginBonusId, 2, 0, 1, ReleaseWindow.Always),
        new(Player.EverydayLoginBonusId, 0, 0, 0, ReleaseWindow.Always),
    ];

    public PlayerLoginBonusesTests()
    {
        _masterDataProviderMock
            .Setup(a => a.LoginBonuses)
            .Returns(() => _loginBonuses);
        _masterDataProviderMock
            .Setup(a => a.LoginBonusContentsOf(It.IsAny<long>()))
            .Returns((long masterLoginBonusId) => masterLoginBonusId switch
            {
                Player.BeginnerLoginBonusId => _contents,
                ComebackLoginBonusId => _comebackContents,
                _ => _everydayContents,
            });
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId switch
            {
                FirstDayGroupId =>
                [
                    new(415100000601, groupId, QuestRewardMasterInfo.ItemRewardType, TicketId, 1),
                    new(415100000602, groupId, QuestRewardMasterInfo.GemRewardType, 0, 2700),
                ],
                LaterDayGroupId => [new(415100000701, groupId, QuestRewardMasterInfo.GemRewardType, 0, 100)],
                EverydayLucreGroupId => [new(415000000101, groupId, QuestRewardMasterInfo.PointRewardType, LucrePointId, 5000)],
                EverydayGemGroupId => [new(415000000401, groupId, QuestRewardMasterInfo.GemRewardType, 0, 200)],
                _ => [],
            });
        _masterDataProviderMock
            .Setup(a => a.LotteryStepsOf(It.IsAny<long>()))
            .Returns([]);
        _masterDataProviderMock
            .Setup(a => a.RateGroupsOf(It.IsAny<long>()))
            .Returns([new LotteryRateGroup(8, 10000)]);
        _masterDataProviderMock
            .Setup(a => a.RewardsOf(It.IsAny<long>()))
            .Returns([new LotteryRewardMasterInfo(1, 2, 999)]);
    }

    [Fact(DisplayName = "Player should receive day 1 of the beginner login bonus, with its ticket and gems kept, at the first receive")]
    public void Test1()
    {
        When("a new player receives the login bonuses");
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);

        Then("I expect day 1 of the beginner bonus, and the ticket and gems kept");
        var expected = new LoginBonusRecord(Player.BeginnerLoginBonusId, Player.FirstLoginBonusLap, 1, Defaults.UtcNow);
        receipt.IsReceived.Should().BeTrue();
        receipt.UpdatedLoginBonuses.Should().Equal(expected);
        receipt.Rewards.Items.Should().Equal(new Balance(TicketId, 1));
        receipt.Rewards.Rewards.Should().Contain(reward => reward.RewardType == QuestRewardMasterInfo.GemRewardType && reward.Quantity == 2700);
        _player.LoginBonuses.Should().Equal(expected);
        _player.Items.Of(TicketId).Quantity.Should().Be(1);
        receipt.Rewards.Gems.Should().Be(2700);
        _player.Gems.Should().Be(2700);
    }

    [Fact(DisplayName = "Player should add the gems of the next day to the gems the player already has")]
    public void Test10()
    {
        Given("the player received day 1 with its 2700 gems");
        _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);

        When("the player receives the next day");
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow.AddDays(1));

        Then("I expect the new balance of 2800, which the client shows as it is");
        receipt.Rewards.Gems.Should().Be(2800);
        _player.Gems.Should().Be(2800);
    }

    [Fact(DisplayName = "Player should receive nothing more on the same day")]
    public void Test2()
    {
        Given("the player received day 1 early in the day");
        _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);

        When("the player receives again two hours later, before the day changes at noon UTC");
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow.AddHours(2));

        Then("I expect nothing received and still one ticket");
        receipt.IsReceived.Should().BeFalse();
        receipt.Rewards.Rewards.Should().BeEmpty();
        _player.Items.Of(TicketId).Quantity.Should().Be(1);
        _player.LoginBonuses.Single().LastReceivedDay.Should().Be(1);
    }

    [Fact(DisplayName = "Player should receive the next day of the bonus on a later day, however many days were missed")]
    public void Test3()
    {
        Given("the player received day 1");
        _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);

        When("the player comes back three days later");
        var later = Defaults.UtcNow.AddDays(3);
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, later);

        Then("I expect day 2 with its gems and no new ticket");
        receipt.UpdatedLoginBonuses.Should().Equal(
            new LoginBonusRecord(Player.BeginnerLoginBonusId, Player.FirstLoginBonusLap, 2, later));
        receipt.Rewards.Rewards.Should().ContainSingle(reward => reward.Quantity == 100);
        receipt.Rewards.Items.Should().BeEmpty();
        _player.Items.Of(TicketId).Quantity.Should().Be(1);
    }

    [Theory(DisplayName = "Player should start a new bonus day at noon UTC, which is 4 am in the Americas region")]
    [InlineData("one second before noon", 11, 59, 59, false)]
    [InlineData("at noon", 12, 0, 0, true)]
    public void Test9(string _, int hour, int minute, int second, bool expectedReceived)
    {
        Given("the player received day 1 at 09:30 UTC");
        _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);

        When("the player receives again the same UTC day");
        var later = new DateTimeOffset(Defaults.UtcNow.Year, Defaults.UtcNow.Month, Defaults.UtcNow.Day, hour, minute, second, TimeSpan.Zero);
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, later);

        Then("I expect day 2 only from noon");
        receipt.IsReceived.Should().Be(expectedReceived);
    }

    [Fact(DisplayName = "Player should receive nothing once every day of the bonus is received, since it runs once")]
    public void Test4()
    {
        Given("the player received all three days");
        for (var day = 0; day < 3; day++)
        {
            _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow.AddDays(day));
        }

        When("the player receives on the next day");
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow.AddDays(3));

        Then("I expect nothing, and the bonus still at its last day");
        receipt.IsReceived.Should().BeFalse();
        _player.LoginBonuses.Single().LastReceivedDay.Should().Be(3);
    }

    [Fact(DisplayName = "Player should receive nothing when the game data has no days for the bonus")]
    public void Test5()
    {
        Given("no login bonus days in the game data");
        _contents = [];

        When("the player receives the login bonuses");
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);

        Then("I expect nothing received and nothing recorded");
        receipt.IsReceived.Should().BeFalse();
        _player.LoginBonuses.Should().BeEmpty();
    }

    [Fact(DisplayName = "Player should spend a ticket on a harvest paid with tickets and return the tickets left")]
    public void Test6()
    {
        Given("a player who received the ticket");
        _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);

        When("the player draws the ticket harvest");
        var outcome = _player.DrawLottery(TicketLottery(), _masterDataProviderMock.Object, _randomProviderMock.Object, Defaults.UtcNow);

        Then("I expect no ticket left, reported as zero");
        outcome.Items.Should().Equal(new Balance(TicketId, 0));
        _player.Items.Of(TicketId).Quantity.Should().Be(0);
    }

    [Fact(DisplayName = "Player should refuse a harvest paid with tickets when there is no ticket, and record no draw")]
    public void Test7()
    {
        When("a player without a ticket draws the ticket harvest");
        var draw = () => _player.DrawLottery(TicketLottery(), _masterDataProviderMock.Object, _randomProviderMock.Object, Defaults.UtcNow);

        Then("I expect the items-insufficient error and no draw recorded");
        draw.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.ItemsInsufficient);
        _player.LotteryOf(TicketLotteryId).Should().BeNull();
    }

    [Fact(DisplayName = "Player should charge nothing for a harvest that is not paid with tickets")]
    public void Test8()
    {
        When("the player draws a harvest with no ticket cost");
        var outcome = _player.DrawLottery(
            TicketLottery() with { ConsumeItemId = 0 }, _masterDataProviderMock.Object, _randomProviderMock.Object, Defaults.UtcNow);

        Then("I expect no items in the outcome");
        outcome.Items.Should().BeEmpty();
    }

    [Fact(DisplayName = "Player should receive day 1 of the everyday login bonus beside day 1 of the beginner bonus, with both rewards")]
    public void Test11()
    {
        Given("an everyday bonus that gives lucre on day 1");
        _everydayContents = [new(Player.EverydayLoginBonusId, 1, EverydayLucreGroupId), new(Player.EverydayLoginBonusId, 2, EverydayGemGroupId)];

        When("a new player receives the login bonuses");
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);

        Then("I expect both bonuses at day 1, and the ticket, gems and lucre kept");
        receipt.UpdatedLoginBonuses.Should().Equal(
            new LoginBonusRecord(Player.BeginnerLoginBonusId, Player.FirstLoginBonusLap, 1, Defaults.UtcNow),
            new LoginBonusRecord(Player.EverydayLoginBonusId, Player.FirstLoginBonusLap, 1, Defaults.UtcNow));
        receipt.Rewards.Items.Should().Equal(new Balance(TicketId, 1));
        receipt.Rewards.Gems.Should().Be(2700);
        _player.Points.Of(LucrePointId).Quantity.Should().Be(5000);
    }

    [Fact(DisplayName = "Player should start the everyday login bonus again from day 1 in its next lap after its last day")]
    public void Test12()
    {
        Given("an everyday bonus of two days, both received");
        _everydayContents = [new(Player.EverydayLoginBonusId, 1, EverydayLucreGroupId), new(Player.EverydayLoginBonusId, 2, EverydayGemGroupId)];
        _contents = [];
        _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);
        _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow.AddDays(1));

        When("the player receives on the third day");
        var third = Defaults.UtcNow.AddDays(2);
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, third);

        Then("I expect day 1 of lap 2 with its lucre, after day 2's gems");
        receipt.UpdatedLoginBonuses.Should().Equal(new LoginBonusRecord(Player.EverydayLoginBonusId, 2, 1, third));
        _player.Gems.Should().Be(200);
        _player.Points.Of(LucrePointId).Quantity.Should().Be(10000);
    }

    [Fact(DisplayName = "Player should receive nothing from a login bonus whose release is closed")]
    public void Test13()
    {
        Given("a beginner bonus whose release closed a day ago");
        _loginBonuses = [new(Player.BeginnerLoginBonusId, 2, 0, 1, new ReleaseWindow(null, Defaults.UtcNow.UtcDateTime.AddDays(-1), false))];

        When("a new player receives the login bonuses");
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);

        Then("I expect nothing received");
        receipt.IsReceived.Should().BeFalse();
        _player.LoginBonuses.Should().BeEmpty();
    }

    [Theory(DisplayName = "Player should start a new bonus day at 4 am in the player's region, for Europe ")]
    [InlineData("one second before 04:00 UTC", 3, 59, 59, false)]
    [InlineData("at 04:00 UTC", 4, 0, 0, true)]
    public void Test14(string _, int hour, int minute, int second, bool expectedReceived)
    {
        Given("a player in Europe who received day 1 at 09:30 UTC");
        _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, GameRegion.Europe, Defaults.UtcNow);

        When("the player receives again early the next UTC day");
        var next = Defaults.UtcNow.AddDays(1);
        var later = new DateTimeOffset(next.Year, next.Month, next.Day, hour, minute, second, TimeSpan.Zero);
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, later);

        Then("I expect day 2 only from 04:00 UTC, the region kept from the first receive");
        receipt.IsReceived.Should().Be(expectedReceived);
        _player.Region.Should().Be(GameRegion.Europe);
    }

    [Theory(DisplayName = "Player should receive the comeback login bonus only after the days away it asks for, when away ")]
    [InlineData("20 days", 20, false)]
    [InlineData("21 days", 21, true)]
    public void Test15(string _, int daysAway, bool expectedReceived)
    {
        Given("a comeback bonus for players away 21 days, and a player who received day 1 of the beginner bonus");
        _loginBonuses = [.. _loginBonuses, new(ComebackLoginBonusId, LoginBonusMasterInfo.CameBackTargetType, 21, 1, ReleaseWindow.Always)];
        _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);

        When("the player comes back");
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow.AddDays(daysAway));

        Then("I expect day 1 of the comeback bonus only after 21 days");
        receipt.UpdatedLoginBonuses.Any(loginBonus => loginBonus.MasterLoginBonusId == ComebackLoginBonusId).Should().Be(expectedReceived);
    }

    [Fact(DisplayName = "Player should keep receiving a started comeback bonus on the next days")]
    public void Test16()
    {
        Given("a player who came back after 30 days and received day 1 of the comeback bonus");
        _loginBonuses = [.. _loginBonuses, new(ComebackLoginBonusId, LoginBonusMasterInfo.CameBackTargetType, 21, 1, ReleaseWindow.Always)];
        _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);
        _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow.AddDays(30));

        When("the player receives the next day");
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow.AddDays(31));

        Then("I expect day 2 of the comeback bonus");
        receipt.UpdatedLoginBonuses.Should().ContainSingle(loginBonus => loginBonus.MasterLoginBonusId == ComebackLoginBonusId)
            .Which.LastReceivedDay.Should().Be(2);
    }

    [Fact(DisplayName = "Player should not receive the comeback bonus on the first receive, having never been away")]
    public void Test17()
    {
        Given("a comeback bonus");
        _loginBonuses = [new(ComebackLoginBonusId, LoginBonusMasterInfo.CameBackTargetType, 21, 1, ReleaseWindow.Always)];

        When("a new player receives the login bonuses");
        var receipt = _player.ReceiveLoginBonuses(_masterDataProviderMock.Object, null, Defaults.UtcNow);

        Then("I expect nothing received");
        receipt.IsReceived.Should().BeFalse();
    }

    #region Helpers

    private static LotteryMasterInfo TicketLottery() => new(TicketLotteryId, 6001003001, 3, 1, 0, 1, 0, TicketId, 0, 0, 0);

    #endregion
}
