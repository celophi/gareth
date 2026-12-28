using Gareth.Api.Tests.TestModels.Gifts;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Gifts;

public class GiftGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long GiftedMasterCharacterId = 600200001001;
    private const long GiftedWeaponId = 3201000099;
    private const long OverPossessionReasonId = 430000000001;
    private const long SpecialLoginBonusReasonId = 430000510001;
    private const long TicketId = 1080002;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private readonly long _characterLimit = 4;
    private const long MemoryGemLimit = 0;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Gems = 100,
        Gifts =
        [
            new GiftDataModel { GiftId = "g00000001", RewardType = 3, ItemId = GiftedMasterCharacterId, ItemCount = 1, MasterReasonId = OverPossessionReasonId, RegisteredAt = Defaults.UtcNowUnixSeconds - 60 },
            new GiftDataModel { GiftId = "g00000002", RewardType = 2, ItemId = TicketId, ItemCount = 2, MasterReasonId = SpecialLoginBonusReasonId, RegisteredAt = Defaults.UtcNowUnixSeconds - 60 },
            new GiftDataModel { GiftId = "g00000003", RewardType = 2, ItemId = TicketId, ItemCount = 1, MasterReasonId = OverPossessionReasonId, RegisteredAt = Defaults.UtcNowUnixSeconds - 120, ReceivedAt = Defaults.UtcNowUnixSeconds - 90 },
            new GiftDataModel { GiftId = "g00000004", RewardType = 2, ItemId = TicketId, ItemCount = 1, MasterReasonId = SpecialLoginBonusReasonId, RegisteredAt = Defaults.UtcNowUnixSeconds - (30 * 24 * 60 * 60) },
        ],
    };

    private readonly TestDummyParameterRequestViewModel _getsRequest = new()
    {
        DummyParameter = 0,
        Hdr = Defaults.Hdr,
    };

    public GiftGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved);
        _gameDatabaseProviderMock
            .Setup(a => a.ListFriendshipsAsync(It.IsAny<long>()))
            .ReturnsAsync([]);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.DefineValueOf(It.IsAny<string>()))
            .Returns((string name) => name switch
            {
                "CHARACTER_MAX_POSSESSION_COUNT_DEFAULT" => _characterLimit,
                "CHARACTER_MAX_POSSESSION_COUNT" => 9,
                "CHARACTER_EXTEND_POSSESSION_COUNT" => 5,
                "CHARACTER_EXTEND_POSSESSION_REQUIRED_GEM" => 20,
                "MEMORY_GEM_MAX_POSSESSION_COUNT_DEFAULT" => MemoryGemLimit,
                _ => 0,
            });
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 4, GiftedWeaponId));

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Gift gets should list the gifts not yet received and not run out")]
    public async Task Test1()
    {
        When("I get the gifts");
        var response = await _httpClient.PostGameAsync("/api/gift/gets", _getsRequest, Defaults.PlayerId);

        Then("I expect the character and the tickets, and not the received gift or the one sent 30 days ago");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestGiftGetsResponseViewModel>();
        body.Gifts.Select(gift => gift.GiftId)
            .Should().Equal("g00000001", "g00000002");
        await response.ShouldContainNoNullsAsync();
    }

    [Fact(DisplayName = "Gift gets should give a gift 30 days, and no end to one that did not fit in a full box")]
    public async Task Test2()
    {
        When("I get the gifts");
        var response = await _httpClient.PostGameAsync("/api/gift/gets", _getsRequest, Defaults.PlayerId);

        Then("I expect no end for the character, and 30 days from when they were sent for the tickets");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestGiftGetsResponseViewModel>();
        body.Gifts.Select(gift => gift.ExpiredAt)
            .Should().Equal(0L, Defaults.UtcNowUnixSeconds - 60 + (30 * 24 * 60 * 60));
    }
}
