using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Staminas;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Staminas;

public class StaminaEventRecoverySpecification : IClassFixture<WebApplicationFactoryFixture>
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

    private readonly PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Gems = 100,
        Items = [new() { MasterId = SmallPotionId, Quantity = 5 }, new() { MasterId = SmallEventPotionId, Quantity = 5 }],
        Stamina = new StaminaDataModel { Quantity = 3, LastUpdatedAt = Defaults.UtcNowUnixSeconds },
        EventStamina = new StaminaDataModel { Quantity = 3, LastUpdatedAt = Defaults.UtcNowUnixSeconds },
    };

    private readonly TestStaminaRecoveryRequestViewModel _request = new() { StaminaRecoveryType = GemRecovery, Hdr = Defaults.Hdr };

    public StaminaEventRecoverySpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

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

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Stamina event recovery should add each potion's stamina to the event stamina, take the potions, and send what is left of them")]
    public async Task Test1()
    {
        Given("two small event potions");
        _request.StaminaRecoveryType = ItemRecovery;
        _request.MasterItemId = SmallEventPotionId;
        _request.Quantity = 2;

        When("I use them on the event stamina");
        var response = await RecoverAsync("/api/stamina/event/recovery");

        Then("I expect 23 event stamina, two item refills counted, three potions left and the gems untouched");
        var body = await response.ReadGameContentAsAsync<TestStaminaRecoveryResponseViewModel>();
        body.UpdatedUserStatus.EventStamina.Should().Be(new TestStaminaViewModel
        {
            Quantity = 23,
            MaxQuantity = MaxEventStamina,
            LastUpdatedTime = Defaults.UtcNowUnixSeconds,
            RecoveryCountByGem = 0,
            RecoveryCountByItem = 2,
            LastStaminaRecoveredAt = Defaults.UtcNowUnixSeconds,
        });
        body.UpdatedUserStatus.Stamina.Quantity.Should().Be(3);
        body.UpdatedItems.Should().Equal(new TestItemViewModel { MasterItemId = SmallEventPotionId, Quantity = 3 });
        body.UpdatedGem.Should().Be(new TestGemViewModel { ChargeAmount = 0, FreeAmount = 100 });
    }

    #region Helpers

    private Task<HttpResponseMessage> RecoverAsync(string path) => _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

    #endregion
}
