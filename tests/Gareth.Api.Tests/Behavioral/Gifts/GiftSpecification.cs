using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Gifts;

public partial class GiftSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long GiftedMasterCharacterId = 600200001001;
    private const long GiftedWeaponId = 3201000099;
    private const long OverPossessionReasonId = 430000000001;
    private const long TicketId = 1080002;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private long _characterLimit = 4;
    private long _memoryGemLimit;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Gems = 100,
        Gifts =
        [
            new GiftDataModel { GiftId = "g00000001", RewardType = 3, ItemId = GiftedMasterCharacterId, ItemCount = 1, MasterReasonId = OverPossessionReasonId, RegisteredAt = Defaults.UtcNowUnixSeconds - 60 },
            new GiftDataModel { GiftId = "g00000002", RewardType = 2, ItemId = TicketId, ItemCount = 2, MasterReasonId = OverPossessionReasonId, RegisteredAt = Defaults.UtcNowUnixSeconds - 60 },
            new GiftDataModel { GiftId = "g00000003", RewardType = 2, ItemId = TicketId, ItemCount = 1, MasterReasonId = OverPossessionReasonId, RegisteredAt = Defaults.UtcNowUnixSeconds - 120, ReceivedAt = Defaults.UtcNowUnixSeconds - 90 },
        ],
    };

    private readonly TestDummyParameterRequestViewModel _getsRequest = new()
    {
        DummyParameter = 0,
        Hdr = Defaults.Hdr,
    };

    private readonly TestGiftReceiveRequestViewModel _receiveRequest = new()
    {
        GiftIds = ["g00000001", "g00000002"],
        Hdr = Defaults.Hdr,
    };

    private readonly TestUserExtendsRequestViewModel _extendsRequest = new()
    {
        UserExtendsType = 1,
        Hdr = Defaults.Hdr,
    };

    public GiftSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback((PlayerDataModel saved) => _player = saved)
            .ReturnsAsync(PlayerSave.Saved);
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
                "MEMORY_GEM_MAX_POSSESSION_COUNT_DEFAULT" => _memoryGemLimit,
                _ => 0,
            });
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 4, GiftedWeaponId));



        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Gift gets should list the gifts not yet received")]
    public async Task Test1()
    {
        When("I get the gifts");
        var response = await _httpClient.PostGameAsync("/api/gift/gets", _getsRequest, Defaults.PlayerId);

        Then("I expect the character and the tickets, and not the gift already received");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("gifts").EnumerateArray().Select(gift => gift.GetProperty("giftId").GetString())
            .Should().Equal("g00000001", "g00000002");
        body.ShouldContainNoNulls();
    }

    [Fact(DisplayName = "Home update should list the gifts not yet received")]
    public async Task Test2()
    {
        When("I update the home");
        var response = await _httpClient.PostGameAsync("/api/home/update", _getsRequest, Defaults.PlayerId);

        Then("I expect two gifts");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("gifts").GetArrayLength().Should().Be(2);
    }

}
