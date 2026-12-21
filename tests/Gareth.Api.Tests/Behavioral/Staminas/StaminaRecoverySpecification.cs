using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Staminas;
using Gareth.Api.Users;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Staminas;

public class StaminaRecoverySpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const int GemRecovery = 1;
    private const int ItemRecovery = 2;
    private const long SmallPotionId = 1061001;
    private const long LargePotionId = 1061002;
    private const long SmallEventPotionId = 1062001;
    private const int MaxStamina = 20;
    private const int MaxEventStamina = 30;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Gems = 100,
        Items = [new() { MasterId = SmallPotionId, Quantity = 5 }, new() { MasterId = SmallEventPotionId, Quantity = 5 }],
        Stamina = new StaminaDataModel { Quantity = 3, LastUpdatedAt = Defaults.UtcNowUnixSeconds },
        EventStamina = new StaminaDataModel { Quantity = 3, LastUpdatedAt = Defaults.UtcNowUnixSeconds },
    };

    private readonly TestStaminaRecoveryRequestViewModel _request = new() { StaminaRecoveryType = GemRecovery, Hdr = Defaults.Hdr };

    public StaminaRecoverySpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.MaxStaminaOf(It.IsAny<int>(), It.IsAny<bool>()))
            .Returns((int rankLevel, bool isEvent) => isEvent ? MaxEventStamina : MaxStamina);
        _masterDataProviderMock
            .Setup(a => a.DefineValueOf(It.IsAny<string>()))
            .Returns((string defineName) => defineName switch
            {
                "STAMINA_RECOVERY_AMOUNT" => 180,
                "STAMINA_MAX_RECOVERY_COUNT" or "EVENT_STAMINA_MAX_RECOVERY_COUNT" => 999,
                _ => 300,
            });
        _masterDataProviderMock
            .Setup(a => a.StaminaGemPriceOf(It.IsAny<int>(), It.IsAny<int>()))
            .Returns((int staminaType, int sortOrder) => sortOrder switch
            {
                1 or 2 => 30,
                3 => 50,
                _ => 0,
            });
        _masterDataProviderMock
            .Setup(a => a.FindStaminaItem(It.IsAny<long>()))
            .Returns((long masterItemId) => masterItemId switch
            {
                SmallPotionId => new StaminaItemMasterInfo(SmallPotionId, QuestChapterMasterInfo.NormalStaminaType, 10),
                LargePotionId => new StaminaItemMasterInfo(LargePotionId, QuestChapterMasterInfo.NormalStaminaType, 100),
                SmallEventPotionId => new StaminaItemMasterInfo(SmallEventPotionId, QuestChapterMasterInfo.EventStaminaType, 10),
                _ => null,
            });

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

    [Fact(DisplayName = "Stamina recovery should sell 180 stamina for the day's first gem price, count it, and send the status and the gems left")]
    public async Task Test1()
    {
        When("I refill with gems");
        var response = await RecoverAsync("/api/stamina/recovery");

        Then("I expect 183 stamina, over the most, one gem refill counted and 70 gems left");
        await response.ShouldBeOkWithGameResponseAsync(new StaminaRecoveryResponseViewModel(
            0,
            ExpectedViewModels.StarterUserStatus() with
            {
                Stamina = new StaminaViewModel(183, MaxStamina, Defaults.UtcNowGameTime, 1, 0, Defaults.UtcNowGameTime),
                EventStamina = new StaminaViewModel(3, MaxEventStamina, Defaults.UtcNowGameTime, 0, 0, GameTime.None),
            },
            new GemStructViewModel(0, 70),
            []));

        Then("I expect it saved");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Gems == 70 && player.Stamina!.Quantity == 183 && player.Stamina.RecoveryCountByGem == 1)),
            Times.Once());
    }

    [Theory(DisplayName = "Stamina recovery with gems after two refills should charge ")]
    [InlineData("the third price when they were today", 60, 50, 3)]
    [InlineData("the first price again when they were on an earlier game day", 2 * 86_400, 70, 1)]
    public async Task Test2(string _, int secondsAgo, int gemsLeft, int refills)
    {
        Given("two gem refills that long ago");
        _player = _player with
        {
            Stamina = new StaminaDataModel
            {
                Quantity = 3, LastUpdatedAt = Defaults.UtcNowUnixSeconds, RecoveryCountByGem = 2, LastRecoveredAt = Defaults.UtcNowUnixSeconds - secondsAgo,
            },
        };

        When("I refill with gems");
        var response = await RecoverAsync("/api/stamina/recovery");

        Then("I expect the gems left and the refills counted");
        var body = await response.ReadGameContentAsAsync<StaminaRecoveryResponseViewModel>();
        body.UpdatedGem.Should().Be(new GemStructViewModel(0, gemsLeft));
        body.UpdatedUserStatus.Stamina.RecoveryCountByGem.Should().Be(refills);
    }

    [Fact(DisplayName = "Stamina recovery should add each potion's stamina to the event stamina, take the potions, and send what is left of them")]
    public async Task Test3()
    {
        Given("two small event potions");
        _request.StaminaRecoveryType = ItemRecovery;
        _request.MasterItemId = SmallEventPotionId;
        _request.Quantity = 2;

        When("I use them on the event stamina");
        var response = await RecoverAsync("/api/stamina/event/recovery");

        Then("I expect 23 event stamina, two item refills counted, three potions left and the gems untouched");
        var body = await response.ReadGameContentAsAsync<StaminaRecoveryResponseViewModel>();
        body.UpdatedUserStatus.EventStamina.Should().Be(new StaminaViewModel(23, MaxEventStamina, Defaults.UtcNowGameTime, 0, 2, Defaults.UtcNowGameTime));
        body.UpdatedUserStatus.Stamina.Quantity.Should().Be(3);
        body.UpdatedItems.Should().Equal(new ItemStructViewModel(SmallEventPotionId, 3));
        body.UpdatedGem.Should().Be(new GemStructViewModel(0, 100));
    }

    [Theory(DisplayName = "Stamina recovery should refuse ")]
    [InlineData("a potion of the other stamina", "/api/stamina/recovery", SmallEventPotionId, 1, "Item 1062001 cannot be used 1 times on stamina 3 of 20.")]
    [InlineData("more potions than the stamina can take", "/api/stamina/recovery", SmallPotionId, 3, "Item 1061001 cannot be used 3 times on stamina 3 of 20.")]
    [InlineData("no potions", "/api/stamina/recovery", SmallPotionId, 0, "Item 1061001 cannot be used 0 times on stamina 3 of 20.")]
    [InlineData("an item that is not a potion", "/api/stamina/recovery", 1010001, 1, "Item 1010001 cannot be used 1 times on stamina 3 of 20.")]
    public async Task Test4(string _, string path, long masterItemId, int quantity, string detail)
    {
        Given("that item and count");
        _request.StaminaRecoveryType = ItemRecovery;
        _request.MasterItemId = masterItemId;
        _request.Quantity = quantity;

        When("I use it");
        var response = await RecoverAsync(path);

        Then("I expect the following error and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "StaminaRecoveryInvalid", "Stamina cannot be refilled this way now.", detail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Stamina recovery should refuse a potion the player does not have")]
    public async Task Test5()
    {
        Given("a large potion the player has none of");
        _request.StaminaRecoveryType = ItemRecovery;
        _request.MasterItemId = LargePotionId;
        _request.Quantity = 1;

        When("I use it");
        var response = await RecoverAsync("/api/stamina/recovery");

        Then("I expect too few items");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("ItemsInsufficient", "The player does not have enough of these items.");
    }

    [Theory(DisplayName = "Stamina recovery with gems should refuse ")]
    [InlineData("a player without the gems", 29, 0, "GemsInsufficient", "A stamina refill costs 30 gems; the player has 29.")]
    [InlineData("a refill past the last price of the day", 100, 3, "StaminaRecoveryInvalid", "The player has used gems 3 times today, the most there are prices for.")]
    public async Task Test6(string _, int gems, int refills, string code, string detail)
    {
        Given("the player's gems and refills today");
        _player = _player with
        {
            Gems = gems,
            Stamina = _player.Stamina! with { RecoveryCountByGem = refills, LastRecoveredAt = Defaults.UtcNowUnixSeconds },
        };

        When("I refill with gems");
        var response = await RecoverAsync("/api/stamina/recovery");

        Then("I expect the following error");
        var title = code == "GemsInsufficient" ? "The player does not have enough gems." : "Stamina cannot be refilled this way now.";
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(code, title, detail);
    }

    #region Helpers

    private Task<HttpResponseMessage> RecoverAsync(string path) => _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

    #endregion
}
