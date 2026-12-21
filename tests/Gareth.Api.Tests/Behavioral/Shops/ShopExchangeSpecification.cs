using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Shops;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Shops;

public class ShopExchangeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long LucreShopItemId = 42030001001;
    private const long TraderItemId = 42060039001;
    private const long FirstTowerItemId = 42050001001;
    private const long SecondTowerItemId = 42050001002;
    private const long CandyRewardGroupId = 420034000056;
    private const long CharacterRewardGroupId = 420034000021;
    private const long MemoryGemRewardGroupId = 420034000099;

    private const long TitleRewardGroupId = 420034000098;

    private const long TradedMasterMemoryGemId = 4001110001;
    private const long WeaponRewardGroupId = 420034000013;
    private const long ShopLanceId = 3201000052;
    private const long CandyId = 1010001;
    private const long LucreId = 401010001;
    private const long TowerPointId = 401030001;
    private const long TradePointItemId = 6007002039;
    private const long TradedMasterCharacterId = 600210301001;
    private const long TradedWeaponId = 3201000099;
    private const int CandyPrice = 5000;
    private const int WeeklyReset = 2;
    private const int PlayerLucre = 12000;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Points = [new() { MasterId = LucreId, Quantity = PlayerLucre }],
        Items = [new() { MasterId = TradePointItemId, Quantity = 250 }],
    };

    private readonly Dictionary<long, ExchangeItemMasterInfo> _exchangeItems = new()
    {
        [LucreShopItemId] = new(LucreShopItemId, ExchangeItemMasterInfo.PointConsumeType, LucreId, CandyPrice, CandyRewardGroupId, 3, WeeklyReset, 0),
        [TraderItemId] = new(TraderItemId, ExchangeItemMasterInfo.ItemConsumeType, TradePointItemId, 200, CharacterRewardGroupId, 0, 0, 0),
        [FirstTowerItemId] = new(FirstTowerItemId, ExchangeItemMasterInfo.PointConsumeType, TowerPointId, 100, CandyRewardGroupId, 1, 0, 0),
        [SecondTowerItemId] = new(SecondTowerItemId, ExchangeItemMasterInfo.PointConsumeType, TowerPointId, 200, CandyRewardGroupId, 1, 0, FirstTowerItemId),
    };

    private readonly TestShopExchangeRequestViewModel _request = new()
    {
        MasterExchangeItemId = LucreShopItemId,
        Count = 1,
        Hdr = Defaults.Hdr,
    };

    public ShopExchangeSpecification(WebApplicationFactoryFixture webApplicationFactory)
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
            .Setup(a => a.FindExchangeItem(It.IsAny<long>()))
            .Returns((long id) => _exchangeItems.GetValueOrDefault(id));
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId switch
            {
                CandyRewardGroupId => [new(413400005601, groupId, QuestRewardMasterInfo.ItemRewardType, CandyId, 1)],
                CharacterRewardGroupId => [new(413400002101, groupId, 3, TradedMasterCharacterId, 1)],
                MemoryGemRewardGroupId => [new(413400009901, groupId, QuestRewardMasterInfo.MemoryGemRewardType, TradedMasterMemoryGemId, 1)],
                TitleRewardGroupId => [new(413400009801, groupId, 11, 700000000001, 1)],
                WeaponRewardGroupId => [new(413400001301, groupId, QuestRewardMasterInfo.WeaponRewardType, ShopLanceId, 1)],
                _ => [],
            });
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 4, TradedWeaponId));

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

    [Fact(DisplayName = "Shop exchange should take the lucre, give the candy, and return the new totals and the exchange count")]
    public async Task Test1()
    {
        When("I buy one candy in the Lucre Shop");
        var response = await ExchangeAsync();

        Then("I expect one candy, 7000 lucre left, and the exchange counted once now");
        await response.ShouldBeOkWithGameResponseAsync(new ShopExchangeResponseViewModel(
            0,
            RewardStructViewModel.Empty.WithBalances([new(CandyId, 1)], [new(LucreId, PlayerLucre - CandyPrice)]),
            new ExchangeStructViewModel(LucreShopItemId, 1, Defaults.UtcNowGameTime)));

        Then("I expect the player saved with the candy, the lucre and the exchange");
        _player.Items.Should().ContainSingle(item => item.MasterId == CandyId && item.Quantity == 1);
        _player.Points.Should().ContainSingle(point => point.MasterId == LucreId && point.Quantity == PlayerLucre - CandyPrice);
        _player.Exchanges.Should().ContainSingle(exchange => exchange.MasterExchangeItemId == LucreShopItemId && exchange.Count == 1);
    }

    [Fact(DisplayName = "Shop exchange should multiply the price and the reward by the count")]
    public async Task Test2()
    {
        Given("a request for two candies");
        _request.Count = 2;

        When("I buy them");
        var response = await ExchangeAsync();

        Then("I expect two candies, 2000 lucre left, and a count of two");
        var body = await response.ReadGameContentAsAsync<ShopExchangeResponseViewModel>();
        body.Reward.Items.Should().Equal(new ItemStructViewModel(CandyId, 2));
        body.Reward.Points.Should().Equal(new PointStructViewModel(LucreId, PlayerLucre - (2 * CandyPrice)));
        body.Exchange.Count.Should().Be(2);
    }

    [Fact(DisplayName = "Shop exchange should return bad request and save nothing when this week's limit would be passed")]
    public async Task Test3()
    {
        Given("two candies bought on Friday, after this week's reset, and a request for two more");
        _player = _player with { Exchanges = [Exchanged(LucreShopItemId, 2, new DateTimeOffset(2026, 12, 11, 13, 0, 0, TimeSpan.Zero))] };
        _request.Count = 2;

        When("I buy them");
        var response = await ExchangeAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "ExchangeLimitReached",
            "This exchange is sold out.",
            $"Exchange {LucreShopItemId} allows 3; the player has 2 and asks for 2.");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Shop exchange should start the weekly count again after Friday's reset")]
    public async Task Test4()
    {
        Given("three candies bought on Thursday's game day, before this week's reset");
        _player = _player with { Exchanges = [Exchanged(LucreShopItemId, 3, new DateTimeOffset(2026, 12, 11, 11, 0, 0, TimeSpan.Zero))] };

        When("I buy one more");
        var response = await ExchangeAsync();

        Then("I expect it to be counted as the first of this week");
        var body = await response.ReadGameContentAsAsync<ShopExchangeResponseViewModel>();
        body.Exchange.Count.Should().Be(1);
    }

    [Fact(DisplayName = "Shop exchange should trade harvest trade points for a new copy of a character, with every weapon the player has")]
    public async Task Test5()
    {
        Given("the trader's character for 200 trade points");
        _request.MasterExchangeItemId = TraderItemId;

        When("I trade");
        var response = await ExchangeAsync();

        Then("I expect the character, its weapon, and 50 trade points left");
        var body = await response.ReadGameContentAsAsync<ShopExchangeResponseViewModel>();
        body.Reward.Characters.Should().ContainSingle(character => character.MasterCharacterId == TradedMasterCharacterId);
        body.Reward.Weapons.Should().Contain(weapon => weapon.MasterWeaponId == TradedWeaponId);
        body.Reward.Items.Should().Equal(new ItemStructViewModel(TradePointItemId, 50));
        _player.Characters.Should().ContainSingle(character => character.MasterCharacterId == TradedMasterCharacterId);
    }

    [Theory(DisplayName = "Shop exchange should return bad request and save nothing when ")]
    [InlineData("the player has too little lucre", LucreShopItemId, 3, "LucreInsufficient", "The player does not have enough lucre.", "Exchange 42030001001 costs 15000 of point 401010001.")]
    [InlineData("the player has too few trade points", TraderItemId, 2, "ItemsInsufficient", "The player does not have enough of these items.", "Exchange 42060039001 costs 400 of item 6007002039.")]
    [InlineData("the player has too few tower points", FirstTowerItemId, 1, "PointsInsufficient", "The player does not have enough of these points.", "Exchange 42050001001 costs 100 of point 401030001.")]
    [InlineData("the exchange is not in the game data", 1, 1, "ExchangeInvalid", "This exchange is not valid.", "No MasterExchangeItem row has id 1.")]
    [InlineData("the count is zero", LucreShopItemId, 0, "ExchangeInvalid", "This exchange is not valid.", "Exchange 42030001001 asks for 0.")]
    [InlineData("the exchange opens only when an earlier one is sold out", SecondTowerItemId, 1, "ExchangeLocked", "This exchange is not open yet.", "Exchange 42050001002 opens when exchange 42050001001 is sold out.")]
    public async Task Test6(
        string _, long masterExchangeItemId, int count, string expectedError, string expectedTitle, string expectedDetail)
    {
        Given("the request");
        _request.MasterExchangeItemId = masterExchangeItemId;
        _request.Count = count;

        When("I send it");
        var response = await ExchangeAsync();

        Then("I expect the following error, and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedTitle, expectedDetail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Shop exchange should open the next exchange of a chain once the earlier one is sold out")]
    public async Task Test7()
    {
        Given("the first tower exchange sold out, and 300 tower points");
        _player = _player with
        {
            Points = [new() { MasterId = TowerPointId, Quantity = 300 }],
            Exchanges = [Exchanged(FirstTowerItemId, 1, Defaults.UtcNow)],
        };
        _request.MasterExchangeItemId = SecondTowerItemId;

        When("I buy the second");
        var response = await ExchangeAsync();

        Then("I expect it, and 100 tower points left");
        var body = await response.ReadGameContentAsAsync<ShopExchangeResponseViewModel>();
        body.Reward.Points.Should().Equal(new PointStructViewModel(TowerPointId, 100));
    }

    [Fact(DisplayName = "Shop exchange should return bad request and save nothing when the reward is one the server does not keep")]
    public async Task Test8()
    {
        Given("a trade for a title");
        _exchangeItems[TraderItemId] = _exchangeItems[TraderItemId] with { MasterRewardGroupId = TitleRewardGroupId };
        _request.MasterExchangeItemId = TraderItemId;

        When("I trade");
        var response = await ExchangeAsync();

        Then("I expect the following error, and the trade points kept");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "RewardNotSupported",
            "This server cannot give this reward yet.",
            $"Exchange {TraderItemId} gives a reward this server does not keep.");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Shop exchange should take gems for an exchange paid with gems, and return the new balance")]
    public async Task Test9()
    {
        Given("a candy for 100 gems, and a player with 150");
        _exchangeItems[LucreShopItemId] = _exchangeItems[LucreShopItemId] with
        {
            ConsumeType = ExchangeItemMasterInfo.GemConsumeType, ConsumeItemId = 0, Amount = 100,
        };
        _player = _player with { Gems = 150 };

        When("I buy it");
        var response = await ExchangeAsync();

        Then("I expect 50 gems as the new balance");
        var body = await response.ReadGameContentAsAsync<ShopExchangeResponseViewModel>();
        body.Reward.Gems.Should().Equal(new GemStructViewModel(0, 50));
        _player.Gems.Should().Be(50);
    }

    [Fact(DisplayName = "Shop exchange should give a weapon, keep it, and send it with the player's weapons")]
    public async Task Test10()
    {
        Given("a trade for a lance");
        _exchangeItems[TraderItemId] = _exchangeItems[TraderItemId] with { MasterRewardGroupId = WeaponRewardGroupId };
        _request.MasterExchangeItemId = TraderItemId;

        When("I trade");
        var response = await ExchangeAsync();

        Then("I expect the lance among the weapons sent and kept, bought now");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<ShopExchangeResponseViewModel>();
        body.Reward.Weapons.Should().Contain(new WeaponStructViewModel(ShopLanceId, GameTime.Of(Defaults.UtcNow)));
        _player.Weapons.Should().ContainSingle(weapon => weapon.MasterWeaponId == ShopLanceId && weapon.RegisteredAt == Defaults.UtcNow.ToUnixTimeSeconds());
    }

    [Fact(DisplayName = "Shop exchange should keep one of a weapon the player already has, with the time it was first kept")]
    public async Task Test11()
    {
        Given("a player who kept the lance before, and a trade for it");
        _player = _player with { Weapons = [new() { MasterWeaponId = ShopLanceId, RegisteredAt = Defaults.RegisteredAtUnixSeconds }] };
        _exchangeItems[TraderItemId] = _exchangeItems[TraderItemId] with { MasterRewardGroupId = WeaponRewardGroupId };
        _request.MasterExchangeItemId = TraderItemId;

        When("I trade");
        var response = await ExchangeAsync();

        Then("I expect the lance once, from before");
        response.ShouldBeOk();
        _player.Weapons.Should().ContainSingle().Which.RegisteredAt.Should().Be(Defaults.RegisteredAtUnixSeconds);
    }

    [Fact(DisplayName = "Shop exchange should give a memory gem, keep it, and send it in the reward")]
    public async Task Test12()
    {
        Given("a trade for a memory gem");
        _exchangeItems[TraderItemId] = _exchangeItems[TraderItemId] with { MasterRewardGroupId = MemoryGemRewardGroupId };
        _request.MasterExchangeItemId = TraderItemId;

        When("I trade");
        var response = await ExchangeAsync();

        Then("I expect a new level 1 gem, sent and kept");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<ShopExchangeResponseViewModel>();
        var expected = new MemoryGemStructViewModel("m00000001", TradedMasterMemoryGemId, 0, 1, 0, string.Empty, false, GameTime.Of(Defaults.UtcNow));
        body.Reward.MemoryGems.Should().Equal(expected);
        _player.MemoryGems.Should().ContainSingle().Which.MasterMemoryGemId.Should().Be(TradedMasterMemoryGemId);
        _player.MemoryGemSequence.Should().Be(1);
    }

    #region Helpers

    private static ExchangeDataModel Exchanged(long masterExchangeItemId, int count, DateTimeOffset at) => new()
    {
        MasterExchangeItemId = masterExchangeItemId,
        Count = count,
        CountedAt = at.ToUnixTimeSeconds(),
    };

    private Task<HttpResponseMessage> ExchangeAsync() =>
        _httpClient.PostGameAsync("/api/shop/exchange", _request, Defaults.PlayerId);

    #endregion
}
