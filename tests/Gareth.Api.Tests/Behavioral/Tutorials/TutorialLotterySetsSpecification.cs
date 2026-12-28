using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Tutorials;
using Gareth.Domain.Characters;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Tutorials;

public class TutorialLotterySetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long RateGroupId = 10;
    private const long RewardGroupId = 100;
    private const long PoolMasterCharacterId = 600200001001;
    private const long PoolWeaponId = 3201000099;
    private const long CompanionMasterCharacterId = 600210305001;
    private const long AvatarWeaponId = 3201000032;
    private const long CompanionWeaponId = 3201000021;
    private const long SecondCompanionWeaponId = 3201000002;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private LotteryMasterInfo? _tutorialLottery = new(Player.TutorialLotteryId, 1, RateGroupId, 1, 0, 0, 0, 0, 0, 0, 0);

    private readonly List<LotteryRewardMasterInfo> _tutorialRewards =
    [
        new(1001, (int)RewardType.Character, PoolMasterCharacterId),
        new(1002, (int)RewardType.Character, CompanionMasterCharacterId),
        new(1003, 2, 777),
    ];

    private readonly TestTutorialLotterySetsRequestViewModel _request = new()
    {
        MasterCharacterId = PoolMasterCharacterId,
        Hdr = Defaults.Hdr,
    };

    public TutorialLotterySetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;

        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.FindLottery(It.IsAny<long>()))
            .Returns(() => _tutorialLottery);
        _masterDataProviderMock
            .Setup(a => a.LotteryStepsOf(It.IsAny<long>()))
            .Returns([]);
        _masterDataProviderMock
            .Setup(a => a.RateGroupsOf(It.IsAny<long>()))
            .Returns(() => [new LotteryRateGroup(RewardGroupId, 100)]);
        _masterDataProviderMock
            .Setup(a => a.RewardsOf(It.IsAny<long>()))
            .Returns(() => _tutorialRewards);
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 4, PoolWeaponId));
        _masterDataProviderMock
            .Setup(a => a.WeaponTypeOf(It.IsAny<long>()))
            .Returns((long masterWeaponId) => masterWeaponId switch
            {
                AvatarWeaponId or SecondCompanionWeaponId => 8,
                CompanionWeaponId => 7,
                _ => 9,
            });

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Tutorial lottery sets should grant the chosen character from the tutorial pool with every weapon the player now has")]
    public async Task Test1()
    {
        When("I confirm the tutorial lottery's character");
        var response = await ConfirmAsync();

        Then("I expect the new character and the weapons of all four characters");
        await response.ShouldBeOkWithGameResponseAsync(new TestTutorialLotterySetsResponseViewModel
        {
            Code = 0,
            Reward = ExpectedViewModels.NoReward with
            {
                Characters =
                [
                    new TestCharacterViewModel
                    {
                        CharacterId = "c00000003",
                        MasterCharacterId = PoolMasterCharacterId,
                        Rarity = 4,
                        Exp = 0,
                        Level = 1,
                        LimitBreakCount = 0,
                        MasterWeaponId = PoolWeaponId,
                        MasterCostumeId = 0,
                        MasterManaBoardPanelIds = [],
                        MasterCharacterStrategyIds = [],
                        MemoryGemId = "",
                        EquipmentIds = [],
                        StatusItems = [],
                        IsLocked = false,
                        RegisteredAt = Defaults.UtcNowUnixSeconds,
                    },
                ],
                Weapons =
                [
                    new TestWeaponViewModel { MasterWeaponId = AvatarWeaponId, RegisteredAt = Defaults.RegisteredAtUnixSeconds },
                    new TestWeaponViewModel { MasterWeaponId = CompanionWeaponId, RegisteredAt = Defaults.RegisteredAtUnixSeconds },
                    new TestWeaponViewModel { MasterWeaponId = SecondCompanionWeaponId, RegisteredAt = Defaults.RegisteredAtUnixSeconds },
                    new TestWeaponViewModel { MasterWeaponId = PoolWeaponId, RegisteredAt = Defaults.UtcNowUnixSeconds },
                ],
                WeaponLevels =
                [
                    new TestWeaponLevelViewModel { WeaponType = 8, Exp = 0, Level = 1 },
                    new TestWeaponLevelViewModel { WeaponType = 7, Exp = 0, Level = 1 },
                    new TestWeaponLevelViewModel { WeaponType = 9, Exp = 0, Level = 1 },
                ],
            },
        });
    }

    [Fact(DisplayName = "Tutorial lottery sets should save the character and the tutorial lottery as drawn once")]
    public async Task Test2()
    {
        When("I confirm the tutorial lottery's character");
        await ConfirmAsync();

        Then("I expect the character and one tutorial lottery draw to have been saved");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Characters.Single().MasterCharacterId == PoolMasterCharacterId
                && player.Lotteries.Single(lottery => lottery.MasterLotteryId == Player.TutorialLotteryId).DrawCount == 1)),
            Times.Once());
    }

    [Fact(DisplayName = "Tutorial lottery sets should return the owned character without granting a copy when the pool character is already owned")]
    public async Task Test3()
    {
        Given("the player chooses the companion, which they already own");
        _request.MasterCharacterId = CompanionMasterCharacterId;

        When("I confirm the tutorial lottery's character");
        var response = await ConfirmAsync();

        Then("I expect the companion back and only the starter weapons");
        var body = await response.ReadGameContentAsAsync<TestTutorialLotterySetsResponseViewModel>();
        body.Reward.Characters.Single().CharacterId.Should().Be(StarterRoster.CompanionCharacterId);
        body.Reward.Weapons.Should().HaveCount(3);

        Then("I expect the tutorial lottery to have been confirmed without a new character");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Characters.Count == 0)),
            Times.Once());
    }

    [Fact(DisplayName = "Tutorial lottery sets should return the same character again when the client repeats the confirmation")]
    public async Task Test4()
    {
        Given("the player already confirmed the pool character");
        await ConfirmAsync();
        _gameDatabaseProviderMock.Invocations.Clear();

        When("I confirm the same character again");
        var response = await ConfirmAsync();

        Then("I expect the same character and no second copy");
        var body = await response.ReadGameContentAsAsync<TestTutorialLotterySetsResponseViewModel>();
        body.Reward.Characters.Single().CharacterId.Should().Be("c00000003");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Tutorial lottery sets should return bad request when the player confirmed a different character before")]
    public async Task Test5()
    {
        Given("the player confirmed the tutorial lottery before and does not own the character asked for");
        _player = _player! with
        {
            Lotteries = [new LotteryDataModel { MasterLotteryId = Player.TutorialLotteryId, DrawCount = 1, LastDrawAt = Defaults.RegisteredAtUnixSeconds, RegisteredAt = Defaults.RegisteredAtUnixSeconds }],
        };

        When("I confirm the tutorial lottery's character");
        var response = await ConfirmAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "TutorialLotteryInvalid",
            "The tutorial lottery cannot grant this character: it is not in the tutorial pool, or a different character was already confirmed.",
            $"The tutorial lottery is already confirmed; {PoolMasterCharacterId} was not granted.");
    }

    [Theory(DisplayName = "Tutorial lottery sets should return bad request when the character is ")]
    [InlineData("not a character reward of the tutorial lottery", 777)]
    [InlineData("not in the tutorial pool at all", 600299999001)]
    public async Task Test6(string _, long masterCharacterId)
    {
        Given("the client asks for a character outside the pool");
        _request.MasterCharacterId = masterCharacterId;

        When("I confirm the tutorial lottery's character");
        var response = await ConfirmAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "TutorialLotteryInvalid",
            "The tutorial lottery cannot grant this character: it is not in the tutorial pool, or a different character was already confirmed.",
            $"{masterCharacterId} is not a character reward of lottery {Player.TutorialLotteryId}.");
    }

    [Fact(DisplayName = "Tutorial lottery sets should return bad request when the master data has no tutorial lottery")]
    public async Task Test7()
    {
        Given("the master data has no tutorial lottery");
        _tutorialLottery = default;

        When("I confirm the tutorial lottery's character");
        var response = await ConfirmAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "TutorialLotteryInvalid",
            "The tutorial lottery cannot grant this character: it is not in the tutorial pool, or a different character was already confirmed.",
            $"{PoolMasterCharacterId} is not a character reward of lottery {Player.TutorialLotteryId}.");
    }

    [Fact(DisplayName = "Tutorial lottery sets should return bad request when no player has the user id")]
    public async Task Test8()
    {
        Given("no player has the user id");
        _player = default;

        When("I confirm the tutorial lottery's character");
        var response = await ConfirmAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    #region Helpers

    private Task<HttpResponseMessage> ConfirmAsync() =>
        _httpClient.PostGameAsync("/api/tutorial/lottery/sets", _request, Defaults.PlayerId);

    #endregion
}
