using Gareth.Api.Lotteries;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Lotteries;

public class LotteryDrawSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long LotteryId = 6001000101;
    private const long RateGroupId = 10;
    private const long CharacterRewardGroupId = 100;
    private const long ItemRewardGroupId = 200;
    private const long DrawnMasterCharacterId = 600200001001;
    private const long DrawnWeaponId = 3201000099;
    private const long AvatarWeaponId = 3201000032;
    private const long CompanionWeaponId = 3201000021;
    private const long SecondCompanionWeaponId = 3201000002;
    private const long CompanionMasterCharacterId = 600210305001;
    private const int ItemRewardType = 2;
    private const long DrawnItemId = 999;
    private const long TicketId = 1080002;
    private const int GemCost = 300;
    private const int PlayerGems = 1000;
    private const int HalfPrice = 1350;
    private const int FullPrice = 2700;
    private const long GuaranteedRateGroupId = 11;
    private const long GuaranteedRewardGroupId = 300;
    private const long GuaranteedMasterCharacterId = 600200002001;
    private const long TradePointItemId = 6007002039;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IRandomProvider> _randomProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Gems = PlayerGems,
    };

    private LotteryMasterInfo? _lottery = new(LotteryId, 1, RateGroupId, 1, GemCost, 0, 0, 0, 0, 0, 0);

    private List<LotteryRateGroup> _rateGroups =
    [
        new(CharacterRewardGroupId, 50),
        new(ItemRewardGroupId, 50),
    ];

    private List<LotteryRewardMasterInfo> _characterRewards =
    [
        new(1001, LotteryRewardMasterInfo.CharacterRewardType, DrawnMasterCharacterId),
    ];

    private readonly List<LotteryRewardMasterInfo> _itemRewards =
    [
        new(2001, ItemRewardType, DrawnItemId),
    ];

    private List<LotteryStepMasterInfo> _steps = [];

    private LotteryPointItemMasterInfo? _pointItem;

    private readonly Queue<int> _rolls = new();

    private readonly TestLotteryDrawRequestViewModel _request = new()
    {
        MasterLotteryId = LotteryId,
        Hdr = Defaults.Hdr,
    };

    public LotteryDrawSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);

        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback((PlayerDataModel saved) => _player = saved)
            .ReturnsAsync(PlayerSave.Saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.FindLottery(It.IsAny<long>()))
            .Returns(() => _lottery);
        _masterDataProviderMock
            .Setup(a => a.LotteryStepsOf(It.IsAny<long>()))
            .Returns(() => _steps);
        _masterDataProviderMock
            .Setup(a => a.FindLotteryPointItem(It.IsAny<long>()))
            .Returns(() => _pointItem);
        _masterDataProviderMock
            .Setup(a => a.RateGroupsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId == GuaranteedRateGroupId ? [new LotteryRateGroup(GuaranteedRewardGroupId, 100)] : _rateGroups);
        _masterDataProviderMock
            .Setup(a => a.RewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId switch
            {
                CharacterRewardGroupId => _characterRewards,
                GuaranteedRewardGroupId => [new LotteryRewardMasterInfo(3001, LotteryRewardMasterInfo.CharacterRewardType, GuaranteedMasterCharacterId)],
                _ => _itemRewards,
            });
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(
                masterCharacterId, 4, masterCharacterId == CompanionMasterCharacterId ? CompanionWeaponId : DrawnWeaponId));
        _masterDataProviderMock
            .Setup(a => a.WeaponTypeOf(It.IsAny<long>()))
            .Returns((long masterWeaponId) => masterWeaponId switch
            {
                AvatarWeaponId or SecondCompanionWeaponId => 8,
                CompanionWeaponId => 7,
                _ => 9,
            });

        _randomProviderMock = webApplicationFactory.Mock<IRandomProvider>();
        _randomProviderMock
            .Setup(a => a.NextInt(It.IsAny<int>()))
            .Returns(() => _rolls.Count > 0 ? _rolls.Dequeue() : 0);

        _responseSigningProviderMock = webApplicationFactory.Mock<IResponseSigningProvider>();
        _responseSigningProviderMock
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);

        _timeProviderMock = webApplicationFactory.Mock<TimeProvider>();
        _timeProviderMock
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Lottery draw should grant a new character with its weapon and return the lottery drawn once today and the gems left")]
    public async Task Test1()
    {
        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the drawn character to be new and granted, with every weapon the player now has");
        await response.ShouldBeOkWithGameResponseAsync(new LotteryDrawResponseViewModel
        {
            Code = 0,
            Lottery = new LotteryStructViewModel(LotteryId, 1, 1, Defaults.UtcNowUnixSeconds, 1, 0, 0, Defaults.UtcNowUnixSeconds),
            LotteryResults = [new LotteryResultStructViewModel(DrawnMasterCharacterId, LotteryRewardMasterInfo.CharacterRewardType, true)],
            Reward = RewardStructViewModel.Empty.WithGranted(
                [new CharacterStructViewModel("c00000003", DrawnMasterCharacterId, 4, 0, 1, 0, DrawnWeaponId, 0, [], [], "", [], [], false, Defaults.UtcNowUnixSeconds)],
                [
                    new WeaponStructViewModel(AvatarWeaponId, Defaults.RegisteredAtUnixSeconds),
                    new WeaponStructViewModel(CompanionWeaponId, Defaults.RegisteredAtUnixSeconds),
                    new WeaponStructViewModel(SecondCompanionWeaponId, Defaults.RegisteredAtUnixSeconds),
                    new WeaponStructViewModel(DrawnWeaponId, Defaults.UtcNowUnixSeconds),
                ],
                [
                    new WeaponLevelStructViewModel(8, 0, 1),
                    new WeaponLevelStructViewModel(7, 0, 1),
                    new WeaponLevelStructViewModel(9, 0, 1),
                ]),
            Gems = [new GemStructViewModel(0, PlayerGems - GemCost)],
        });
    }

    [Fact(DisplayName = "Lottery draw should save the granted character and the lottery's draw count")]
    public async Task Test2()
    {
        When("I draw the lottery");
        await DrawAsync();

        Then("I expect the player to have been saved with the new character and the draw");
        var expected = new PlayerDataModel
        {
            Characters =
            [
                new CharacterDataModel
                {
                    CharacterId = "c00000003",
                    MasterCharacterId = DrawnMasterCharacterId,
                    Rarity = 4,
                    Level = 1,
                    MasterWeaponId = DrawnWeaponId,
                    RegisteredAt = Defaults.UtcNowUnixSeconds,
                },
            ],
            CharacterSequence = 3,
            Lotteries =
            [
                new LotteryDataModel { MasterLotteryId = Player.TutorialLotteryId, LastDrawAt = Defaults.RegisteredAtUnixSeconds, RegisteredAt = Defaults.RegisteredAtUnixSeconds },
                new LotteryDataModel { MasterLotteryId = LotteryId, DrawCount = 1, DailyDrawCount = 1, LastDrawAt = Defaults.UtcNowUnixSeconds, RegisteredAt = Defaults.UtcNowUnixSeconds },
            ],
        };
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(ItShould.Be(
                expected,
                options => options
                    .Including(player => player.Characters)
                    .Including(player => player.CharacterSequence)
                    .Including(player => player.Lotteries))),
            Times.Once());
    }

    [Fact(DisplayName = "Lottery draw should grant another copy of a character the player already has, with a result that is not new")]
    public async Task Test3()
    {
        Given("the lottery's only character is the companion");
        _characterRewards = [new(1002, LotteryRewardMasterInfo.CharacterRewardType, CompanionMasterCharacterId)];

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect a result that is not new and a new copy of the companion with its own id");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.LotteryResults.Should().Equal(new LotteryResultStructViewModel(CompanionMasterCharacterId, LotteryRewardMasterInfo.CharacterRewardType, false));
        body.Reward.Characters.Should().ContainSingle()
            .Which.Should().Match<CharacterStructViewModel>(character =>
                character.MasterCharacterId == CompanionMasterCharacterId && character.CharacterId == "c00000003");
    }

    [Theory(DisplayName = "Lottery draw should pick the rate group by weight when the roll is ")]
    [InlineData("below the first group's rate", 49, DrawnMasterCharacterId)]
    [InlineData("at the first group's rate", 50, DrawnItemId)]
    public async Task Test4(string _, int roll, long expectedRewardId)
    {
        Given("the rate roll is set");
        _rolls.Enqueue(roll);

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the reward from the group the roll falls in");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.LotteryResults.Single().LotteryRewardId.Should().Be(expectedRewardId);

        Then("I expect the rate roll to have been drawn over the total rate");
        _randomProviderMock.Verify(a => a.NextInt(100), Times.Once());
    }

    [Fact(DisplayName = "Lottery draw should return a result that is not new for a reward that is not a character")]
    public async Task Test5()
    {
        Given("the roll lands in the item group");
        _rolls.Enqueue(50);

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect an item result that is not new and no granted character");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.LotteryResults.Should().Equal(new LotteryResultStructViewModel(DrawnItemId, ItemRewardType, false));
        body.Reward.Characters.Should().BeEmpty();
    }

    [Fact(DisplayName = "Lottery draw should draw as many rewards as the lottery's reward count")]
    public async Task Test6()
    {
        Given("the lottery gives three rewards a draw, and the rolls land in the item, character and item groups");
        _lottery = _lottery! with { RewardCount = 3 };
        _rolls.Enqueue(60);
        _rolls.Enqueue(0);
        _rolls.Enqueue(0);
        _rolls.Enqueue(0);
        _rolls.Enqueue(99);

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect three results in the order they were drawn");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.LotteryResults.Select(result => result.LotteryRewardId).Should().Equal(DrawnItemId, DrawnMasterCharacterId, DrawnItemId);
    }

    [Fact(DisplayName = "Lottery draw should grant a copy for each result and mark only the first new when one draw gives a character twice")]
    public async Task Test16()
    {
        Given("the lottery gives two rewards a draw, and both rolls land on the same new character");
        _lottery = _lottery! with { RewardCount = 2 };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the first result new, the second not, and two copies with their own ids in draw order");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.LotteryResults.Should().Equal(
            new LotteryResultStructViewModel(DrawnMasterCharacterId, LotteryRewardMasterInfo.CharacterRewardType, true),
            new LotteryResultStructViewModel(DrawnMasterCharacterId, LotteryRewardMasterInfo.CharacterRewardType, false));
        body.Reward.Characters.Select(character => (character.CharacterId, character.MasterCharacterId)).Should().Equal(
            ("c00000003", DrawnMasterCharacterId),
            ("c00000004", DrawnMasterCharacterId));

        Then("I expect the player to have been saved with two copies");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Characters.Count == 2 && player.CharacterSequence == 4)),
            Times.Once());
    }

    [Fact(DisplayName = "Lottery draw should fall back to the last rate group when the rates sum to zero")]
    public async Task Test7()
    {
        Given("both rate groups have a rate of zero");
        _rateGroups = [new(CharacterRewardGroupId, 0), new(ItemRewardGroupId, 0)];

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the reward from the last group");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.LotteryResults.Single().LotteryRewardId.Should().Be(DrawnItemId);
    }

    [Theory(DisplayName = "Lottery draw should allow a draw when the lottery ")]
    [InlineData("has no draw limit", 0)]
    [InlineData("has draws left", 6)]
    public async Task Test8(string _, int limitDrawCount)
    {
        Given("the player has drawn the lottery five times");
        _lottery = _lottery! with { LimitDrawCount = limitDrawCount };
        _player = _player! with
        {
            Lotteries = [new LotteryDataModel { MasterLotteryId = LotteryId, DrawCount = 5, LastDrawAt = Defaults.RegisteredAtUnixSeconds, RegisteredAt = Defaults.RegisteredAtUnixSeconds }],
        };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the sixth draw to be counted");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.Lottery.DrawCount.Should().Be(6);
    }

    [Fact(DisplayName = "Lottery draw should return bad request when the player has used every draw of the lottery")]
    public async Task Test9()
    {
        Given("the lottery allows five draws and the player has drawn five");
        _lottery = _lottery! with { LimitDrawCount = 5 };
        _player = _player! with
        {
            Lotteries = [new LotteryDataModel { MasterLotteryId = LotteryId, DrawCount = 5, LastDrawAt = Defaults.RegisteredAtUnixSeconds, RegisteredAt = Defaults.RegisteredAtUnixSeconds }],
        };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "LotteryLimitReached",
            "The lottery has reached its draw limit for this player.",
            $"Lottery {LotteryId} allows 5 draws.");

        Then("I expect nothing to have been saved");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Lottery draw should return bad request when no lottery has the id")]
    public async Task Test10()
    {
        Given("the master data has no such lottery");
        _lottery = default;

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "LotteryNotFound",
            "No MasterLottery row matches the supplied lottery id.",
            $"No MasterLottery row has id {LotteryId}.");
    }

    [Fact(DisplayName = "Lottery draw should return bad request when the lottery has no rate groups")]
    public async Task Test11()
    {
        Given("the lottery's rate group has no rows");
        _rateGroups = [];

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "LotteryNotFound",
            "No MasterLottery row matches the supplied lottery id.",
            $"Lottery {LotteryId} has no rate group rows.");
    }

    [Fact(DisplayName = "Lottery draw should return bad request when the drawn rate group has no rewards")]
    public async Task Test12()
    {
        Given("the character reward group has no rows");
        _characterRewards = [];

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "LotteryNotFound",
            "No MasterLottery row matches the supplied lottery id.",
            $"Reward group {CharacterRewardGroupId} has no reward rows.");
    }

    [Fact(DisplayName = "Lottery draw should neither grant nor save nor count the tutorial lottery, since the tutorial lets the player redraw until they confirm")]
    public async Task Test13()
    {
        Given("I draw the tutorial lottery");
        _request.MasterLotteryId = Player.TutorialLotteryId;
        _lottery = _lottery! with { MasterLotteryId = Player.TutorialLotteryId, GemCost = 0 };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect a new character result that is not granted, and the tutorial lottery still undrawn");
        await response.ShouldBeOkWithGameResponseAsync(new
        {
            Lottery = new LotteryStructViewModel(Player.TutorialLotteryId, 0, 0, Defaults.RegisteredAtUnixSeconds, 0, 0, 0, Defaults.RegisteredAtUnixSeconds),
            LotteryResults = new[] { new LotteryResultStructViewModel(DrawnMasterCharacterId, LotteryRewardMasterInfo.CharacterRewardType, true) },
            Reward = new { Characters = Array.Empty<CharacterStructViewModel>() },
        });

        Then("I expect nothing to have been saved");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Lottery draw should count the draw again from one on a new day")]
    public async Task Test14()
    {
        Given("the player drew the lottery three times yesterday");
        _player = _player! with
        {
            Lotteries = [new LotteryDataModel { MasterLotteryId = LotteryId, DrawCount = 3, DailyDrawCount = 3, LastDrawAt = Defaults.UtcNowUnixSeconds - 86400, RegisteredAt = Defaults.RegisteredAtUnixSeconds }],
        };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect four draws in all and one today");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.Lottery.Should().BeEquivalentTo(
            new LotteryStructViewModel(LotteryId, 4, 1, Defaults.UtcNowUnixSeconds, 4, 0, 0, Defaults.RegisteredAtUnixSeconds));
    }

    [Fact(DisplayName = "Lottery draw should return bad request when no player has the user id")]
    public async Task Test15()
    {
        Given("no player has the user id");
        _player = default;

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    [Fact(DisplayName = "Lottery draw should spend a ticket on a harvest paid with tickets and return the tickets left")]
    public async Task Test17()
    {
        Given("a harvest that costs one ticket, and a player with two");
        _lottery = _lottery! with { GemCost = 0, TicketCost = 1, ConsumeItemId = TicketId };
        _player = _player! with { Items = [new BalanceDataModel { MasterId = TicketId, Quantity = 2 }] };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect one ticket left in the response's items");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.Items.Should().Equal(new ItemStructViewModel(TicketId, 1));

        Then("I expect the player saved with one ticket");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Items.Single().Quantity == 1)),
            Times.Once());
    }

    [Fact(DisplayName = "Lottery draw should return bad request and save nothing when the player has no ticket for a harvest paid with tickets")]
    public async Task Test18()
    {
        Given("a harvest that costs one ticket, and a player with none");
        _lottery = _lottery! with { GemCost = 0, TicketCost = 1, ConsumeItemId = TicketId };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "ItemsInsufficient",
            "The player does not have enough of these items.",
            $"Lottery {LotteryId} costs 1 of item {TicketId}.");

        Then("I expect nothing to have been saved");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Lottery draw should spend the gems of a harvest paid with gems and return the gems left as the client's new balance")]
    public async Task Test19()
    {
        Given("a harvest that costs 300 gems, and a player with 1000");
        _lottery = _lottery! with { GemCost = GemCost };
        _player = _player! with { Gems = PlayerGems };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect 700 free gems in the response's gems and no tickets in its items");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.Gems.Should().Equal(new GemStructViewModel(0, PlayerGems - GemCost));
        body.Items.Should().BeEmpty();

        Then("I expect the player saved with 700 gems");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Gems == PlayerGems - GemCost)),
            Times.Once());
    }

    [Fact(DisplayName = "Lottery draw should return bad request and save nothing when the player has too few gems for a harvest paid with gems")]
    public async Task Test20()
    {
        Given("a harvest that costs 300 gems, and a player with 299");
        _player = _player! with { Gems = GemCost - 1 };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "GemsInsufficient",
            "The player does not have enough gems.",
            $"Lottery {LotteryId} costs {GemCost} gems; the player has {GemCost - 1}.");

        Then("I expect nothing to have been saved");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Lottery draw should leave the gems out of the response when the harvest is paid with tickets")]
    public async Task Test21()
    {
        Given("a harvest that costs one ticket, and a player with one ticket and 1000 gems");
        _lottery = _lottery! with { GemCost = 0, TicketCost = 1, ConsumeItemId = TicketId };
        _player = _player! with { Items = [new BalanceDataModel { MasterId = TicketId, Quantity = 1 }] };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect no gems in the response, so the client keeps its balance");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.Gems.Should().BeEmpty();

        Then("I expect the player's gems unchanged");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Gems == PlayerGems)),
            Times.Once());
    }

    [Fact(DisplayName = "Lottery draw should charge the first step's half price for a first ten-draw, and send the step and the lottery's points")]
    public async Task Test22()
    {
        Given("a ten-draw for 2700 gems and 10 points whose first step costs 1350, and a player with 3000 gems");
        _lottery = _lottery! with { RewardCount = 10, GemCost = FullPrice, Point = 10 };
        _steps = [Step(1, 0, HalfPrice)];
        _player = _player! with { Gems = 3000 };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect 1650 gems left, ten results, step 1 and 10 points");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.Gems.Should().Equal(new GemStructViewModel(0, 3000 - HalfPrice));
        body.LotteryResults.Should().HaveCount(10);
        body.Lottery.Should().Be(new LotteryStructViewModel(LotteryId, 1, 1, Defaults.UtcNowUnixSeconds, 1, 1, 10, Defaults.UtcNowUnixSeconds));

        Then("I expect the step and the points saved");
        _player!.Lotteries.Should().ContainSingle(lottery => lottery.MasterLotteryId == LotteryId && lottery.Step == 1 && lottery.Point == 10);
    }

    [Fact(DisplayName = "Lottery draw should charge the lottery's full price once the half-price step is used, and keep adding points")]
    public async Task Test23()
    {
        Given("a ten-draw whose only step, the first, is already drawn, and a player with 3000 gems");
        _lottery = _lottery! with { RewardCount = 10, GemCost = FullPrice, Point = 10 };
        _steps = [Step(1, 0, HalfPrice)];
        _player = _player! with { Gems = 3000, Lotteries = [DrawnLottery(step: 1, points: 10)] };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect 300 gems left, step 2 and 20 points");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.Gems.Should().Equal(new GemStructViewModel(0, 3000 - FullPrice));
        body.Lottery.Step.Should().Be(2);
        body.Lottery.Point.Should().Be(20);
    }

    [Fact(DisplayName = "Lottery draw should go back to the step a step-up names next, and charge that step's price")]
    public async Task Test24()
    {
        Given("a step-up whose third step leads back to the first, after its third step was drawn");
        _lottery = _lottery! with { RewardCount = 10, GemCost = FullPrice, Point = 10 };
        _steps = [Step(1, 2, 1000), Step(2, 3, 1700), Step(3, 1, FullPrice)];
        _player = _player! with { Gems = 3000, Lotteries = [DrawnLottery(step: 3, points: 30)] };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the first step again, at 1000 gems");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.Gems.Should().Equal(new GemStructViewModel(0, 2000));
        body.Lottery.Step.Should().Be(1);
    }

    [Fact(DisplayName = "Lottery draw should give a free step-up step for nothing, and use a step's own points when it has some")]
    public async Task Test25()
    {
        Given("a step-up whose second step is free and worth 5 points");
        _lottery = _lottery! with { RewardCount = 10, GemCost = FullPrice, Point = 10 };
        _steps = [Step(1, 2, HalfPrice), Step(2, 1, 0) with { Point = 5 }];
        _player = _player! with { Gems = 0, Lotteries = [DrawnLottery(step: 1, points: 10)] };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect no gems spent, so none in the response, step 2 and 15 points");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.Gems.Should().BeEmpty();
        body.Lottery.Step.Should().Be(2);
        body.Lottery.Point.Should().Be(15);
    }

    [Fact(DisplayName = "Lottery draw should draw the tenth result of a ten-draw from the lottery's guaranteed rate group")]
    public async Task Test26()
    {
        Given("a ten-draw that draws items, whose tenth result comes from a rate group of one character");
        _lottery = _lottery! with { RewardCount = 10, GemCost = FullPrice, ReplaceRateGroupStep = 10, ReplaceRateGroupId = GuaranteedRateGroupId };
        _rateGroups = [new LotteryRateGroup(ItemRewardGroupId, 100)];
        _player = _player! with { Gems = FullPrice };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect nine items from the normal rate groups and the guaranteed character last");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.LotteryResults.Take(9).Should().OnlyContain(result => result.LotteryRewardId == DrawnItemId);
        body.LotteryResults[9].LotteryRewardId.Should().Be(GuaranteedMasterCharacterId);
    }

    [Fact(DisplayName = "Lottery draw should give the harvest's points as its banner's trade point item, and return the new total")]
    public async Task Test27()
    {
        Given("a ten-draw worth 10 points on a banner with a trade point item, and a player with 25 of that item");
        _lottery = _lottery! with { RewardCount = 10, GemCost = FullPrice, Point = 10 };
        _pointItem = new LotteryPointItemMasterInfo(TradePointItemId, 1, 10000);
        _player = _player! with { Gems = FullPrice, Items = [new BalanceDataModel { MasterId = TradePointItemId, Quantity = 25 }] };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect 35 trade points in the response's items and saved");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.Items.Should().Equal(new ItemStructViewModel(TradePointItemId, 35));
        _player!.Items.Should().ContainSingle(item => item.MasterId == TradePointItemId && item.Quantity == 35);
    }

    [Fact(DisplayName = "Lottery draw should stop the trade points at their item's limit")]
    public async Task Test28()
    {
        Given("a harvest worth 10 points, and a player 4 points under the limit of 10000");
        _lottery = _lottery! with { Point = 10 };
        _pointItem = new LotteryPointItemMasterInfo(TradePointItemId, 1, 10000);
        _player = _player! with { Items = [new BalanceDataModel { MasterId = TradePointItemId, Quantity = 9996 }] };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the trade points at 10000");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.Items.Should().Equal(new ItemStructViewModel(TradePointItemId, 10000));
    }

    [Fact(DisplayName = "Lottery draw should give no trade points when the banner has no trade point item")]
    public async Task Test29()
    {
        Given("a harvest worth 10 points on a banner without a trade point item");
        _lottery = _lottery! with { Point = 10 };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect no items in the response");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.Items.Should().BeEmpty();
    }

    [Fact(DisplayName = "Lottery draw should send a drawn character to the gift box when the character box is full")]
    public async Task Test30()
    {
        Given("a character box that holds only the three starters, and a draw that gives a character");
        _masterDataProviderMock
            .Setup(a => a.DefineValueOf("CHARACTER_MAX_POSSESSION_COUNT_DEFAULT"))
            .Returns(3);
        _masterDataProviderMock
            .Setup(a => a.DefineValueOf("GIFT_OVER_POSSESSION_REASON_ID"))
            .Returns(430000000001);

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the character as a gift in the reward, and no character granted");
        var body = await response.ReadGameJsonAsync();
        var reward = body.GetProperty("reward");
        reward.GetProperty("characters").GetArrayLength().Should().Be(0);
        reward.GetProperty("gifts").GetRawText().Should().Be(
            $$"""[{"giftId":"g00000001","rewardType":3,"itemId":{{DrawnMasterCharacterId}},"itemCount":1,"masterRewardId":0,"masterReasonId":430000000001,"isReceived":false,"registeredAt":{{Defaults.UtcNowUnixSeconds}},"startAt":{{Defaults.UtcNowUnixSeconds}},"expiredAt":{{Defaults.UtcNowUnixSeconds + (3650 * 86400)}},"receivedAt":0}]""");

        Then("I expect the gift saved and no drawn character kept");
        _player!.Gifts.Should().ContainSingle(gift => gift.ItemId == DrawnMasterCharacterId && gift.ReceivedAt == null);
        _player.Characters.Should().BeEmpty();
    }

    [Fact(DisplayName = "Lottery draw should keep a drawn memory gem and send it in the reward, marked new the first time")]
    public async Task Test31()
    {
        Given("a draw that gives a memory gem");
        _characterRewards = [new(1003, LotteryRewardMasterInfo.MemoryGemRewardType, 4001010003)];

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the gem new, sent at level 1 and kept");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("lotteryResults")[0].GetProperty("isNewGained").GetBoolean().Should().BeTrue();
        body.GetProperty("reward").GetProperty("memoryGems").GetRawText().Should().Be(
            $$"""[{"memoryGemId":"m00000001","masterMemoryGemId":4001010003,"exp":0,"level":1,"limitBreakCount":0,"characterId":"","isLocked":false,"registeredAt":{{Defaults.UtcNowUnixSeconds}}}]""");
        _player!.MemoryGems.Should().ContainSingle().Which.MasterMemoryGemId.Should().Be(4001010003);
    }

    [Fact(DisplayName = "Lottery draw should send a drawn memory gem to the gift box when the gem box is full")]
    public async Task Test33()
    {
        Given("a gem box of 1 that is full, and a draw that gives a memory gem");
        _masterDataProviderMock
            .Setup(a => a.DefineValueOf("MEMORY_GEM_MAX_POSSESSION_COUNT_DEFAULT"))
            .Returns(1);
        _player = _player! with { MemoryGems = [new MemoryGemDataModel { MemoryGemId = "m00000001", MasterMemoryGemId = 4001000001 }] };
        _characterRewards = [new(1003, LotteryRewardMasterInfo.MemoryGemRewardType, 4001010003)];

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect no gem in the reward and the gem as a gift");
        var reward = (await response.ReadGameJsonAsync()).GetProperty("reward");
        reward.GetProperty("memoryGems").GetArrayLength().Should().Be(0);
        reward.GetProperty("gifts").EnumerateArray().Single().GetProperty("itemId").GetInt64().Should().Be(4001010003);

        Then("I expect the gift saved and the gem box unchanged");
        _player!.MemoryGems.Should().ContainSingle();
        _player.Gifts.Should().ContainSingle(gift => gift.RewardType == 4 && gift.ItemId == 4001010003 && gift.ReceivedAt == null);
    }

    [Fact(DisplayName = "Lottery draw should count every pull toward the lottery missions and send their new progress")]
    public async Task Test32()
    {
        Given("a mission to draw ten times");
        _masterDataProviderMock.SetUpMissionList();

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the mission counted once for each result");
        var body = await response.ReadGameJsonAsync();
        var pulls = body.GetProperty("lotteryResults").GetArrayLength();
        pulls.Should().BePositive();
        body.GetProperty("missions").EnumerateArray().Select(mission => mission.GetRawText()).Should().Contain(
            $$"""{"masterMissionId":{{TestMissionMasterData.LotteryMissionId}},"progress":{{pulls}},"status":1}""");
    }

    #region Helpers

    private static LotteryStepMasterInfo Step(int step, int nextStep, int gemCost) =>
        new(LotteryId, step, nextStep, RateGroupId, 0, 0, 10, gemCost, 0, 0);

    private static LotteryDataModel DrawnLottery(int step, int points) => new()
    {
        MasterLotteryId = LotteryId,
        DrawCount = 1,
        LastDrawAt = Defaults.RegisteredAtUnixSeconds,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Step = step,
        Point = points,
    };

    private Task<HttpResponseMessage> DrawAsync() =>
        _httpClient.PostGameAsync("/api/lottery/draw", _request, Defaults.PlayerId);

    #endregion
}
