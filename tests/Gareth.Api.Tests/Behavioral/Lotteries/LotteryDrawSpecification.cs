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
    };

    private LotteryMasterInfo? _lottery = new(LotteryId, 1, RateGroupId, 1, 300, 0, 0);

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
        new(2001, ItemRewardType, 999),
    ];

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
            .Returns(Task.CompletedTask);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.FindLottery(It.IsAny<long>()))
            .Returns(() => _lottery);
        _masterDataProviderMock
            .Setup(a => a.RateGroupsOf(It.IsAny<long>()))
            .Returns(() => _rateGroups);
        _masterDataProviderMock
            .Setup(a => a.RewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId == CharacterRewardGroupId ? _characterRewards : _itemRewards);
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

    [Fact(DisplayName = "Lottery draw should grant a new character with its weapon and return the lottery drawn once today")]
    public async Task Test1()
    {
        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the drawn character to be new and granted, with every weapon the player now has");
        await response.ShouldBeOkWithGameResponseAsync(new LotteryDrawResponseViewModel
        {
            Code = 0,
            Lottery = new LotteryStructViewModel(LotteryId, 1, 1, Defaults.UtcNowUnixSeconds, 1, 0, 0, Defaults.UtcNowUnixSeconds),
            LotteryResults = [new LotteryResultStructViewModel(1001, LotteryRewardMasterInfo.CharacterRewardType, true)],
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

    [Fact(DisplayName = "Lottery draw should not grant a character the player already has")]
    public async Task Test3()
    {
        Given("the lottery's only character is the companion");
        _characterRewards = [new(1002, LotteryRewardMasterInfo.CharacterRewardType, CompanionMasterCharacterId)];

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect a result that is not new and no granted character");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.LotteryResults.Should().Equal(new LotteryResultStructViewModel(1002, LotteryRewardMasterInfo.CharacterRewardType, false));
        body.Reward.Characters.Should().BeEmpty();
    }

    [Theory(DisplayName = "Lottery draw should pick the rate group by weight when the roll is ")]
    [InlineData("below the first group's rate", 49, 1001L)]
    [InlineData("at the first group's rate", 50, 2001L)]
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
        body.LotteryResults.Should().Equal(new LotteryResultStructViewModel(2001, ItemRewardType, false));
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
        body.LotteryResults.Select(result => result.LotteryRewardId).Should().Equal(2001, 1001, 2001);
    }

    [Fact(DisplayName = "Lottery draw should grant a character once and mark only its first result new when one draw gives it twice")]
    public async Task Test16()
    {
        Given("the lottery gives two rewards a draw, and both rolls land on the same new character");
        _lottery = _lottery! with { RewardCount = 2 };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect the first result new, the second not, and one granted character");
        var body = await response.ReadGameContentAsAsync<LotteryDrawResponseViewModel>();
        body.LotteryResults.Should().Equal(
            new LotteryResultStructViewModel(1001, LotteryRewardMasterInfo.CharacterRewardType, true),
            new LotteryResultStructViewModel(1001, LotteryRewardMasterInfo.CharacterRewardType, false));
        body.Reward.Characters.Should().ContainSingle(character => character.MasterCharacterId == DrawnMasterCharacterId);

        Then("I expect the player to have been saved with one copy");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Characters.Count == 1)),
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
        body.LotteryResults.Single().LotteryRewardId.Should().Be(2001);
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
        _lottery = _lottery! with { MasterLotteryId = Player.TutorialLotteryId };

        When("I draw the lottery");
        var response = await DrawAsync();

        Then("I expect a new character result that is not granted, and the tutorial lottery still undrawn");
        await response.ShouldBeOkWithGameResponseAsync(new
        {
            Lottery = new LotteryStructViewModel(Player.TutorialLotteryId, 0, 0, Defaults.RegisteredAtUnixSeconds, 0, 0, 0, Defaults.RegisteredAtUnixSeconds),
            LotteryResults = new[] { new LotteryResultStructViewModel(1001, LotteryRewardMasterInfo.CharacterRewardType, true) },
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

    #region Helpers

    private Task<HttpResponseMessage> DrawAsync() =>
        _httpClient.PostGameAsync("/api/lottery/draw", _request, Defaults.PlayerId);

    #endregion
}
