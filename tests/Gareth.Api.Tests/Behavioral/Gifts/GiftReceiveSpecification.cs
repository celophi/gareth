using Gareth.Api.Tests.TestModels.Gifts;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Gifts;

public class GiftReceiveSpecification : IClassFixture<WebApplicationFactoryFixture>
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

    private readonly TestGiftReceiveRequestViewModel _receiveRequest = new()
    {
        GiftIds = ["g00000001", "g00000002"],
        Hdr = Defaults.Hdr,
    };

    public GiftReceiveSpecification(WebApplicationFactoryFixture webApplicationFactory)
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
                "MEMORY_GEM_MAX_POSSESSION_COUNT_DEFAULT" => _memoryGemLimit,
                _ => 0,
            });
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 4, GiftedWeaponId));

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Gift receive should give the character and the tickets of the gifts, and mark them received")]
    public async Task Test1()
    {
        When("I receive both gifts while the box has room for one more character");
        var response = await _httpClient.PostGameAsync("/api/gift/receive", _receiveRequest, Defaults.PlayerId);

        Then("I expect both gifts received now, the character granted and the tickets kept");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("gifts").EnumerateArray().Should().OnlyContain(gift =>
            gift.GetProperty("isReceived").GetBoolean() && gift.GetProperty("receivedAt").GetInt64() == Defaults.UtcNowUnixSeconds);
        var reward = body.GetProperty("reward");
        reward.GetProperty("characters").EnumerateArray().Single().GetProperty("masterCharacterId").GetInt64().Should().Be(GiftedMasterCharacterId);
        reward.GetProperty("items").GetRawText().Should().Be($$"""[{"masterItemId":{{TicketId}},"quantity":2}]""");
        reward.GetProperty("weapons").EnumerateArray().Should().Contain(weapon => weapon.GetProperty("masterWeaponId").GetInt64() == GiftedWeaponId);
        body.ShouldContainNoNulls();

        Then("I expect the player saved with the character, the tickets and an empty gift box");
        _player!.Characters.Should().ContainSingle(character => character.MasterCharacterId == GiftedMasterCharacterId);
        _player.Items.Should().ContainSingle(item => item.MasterId == TicketId && item.Quantity == 2);
        _player.Gifts.Should().BeEmpty();
    }

    [Fact(DisplayName = "Gift receive should keep a character gift in the box while the character box is full")]
    public async Task Test2()
    {
        Given("a character box that holds only the three starters");
        _characterLimit = 3;

        When("I receive both gifts");
        var response = await _httpClient.PostGameAsync("/api/gift/receive", _receiveRequest, Defaults.PlayerId);

        Then("I expect only the tickets received, and the character gift still waiting");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("gifts").EnumerateArray().Select(gift => gift.GetProperty("giftId").GetString()).Should().Equal("g00000002");
        _player!.Gifts.Select(gift => gift.GiftId).Should().Equal("g00000001");
    }

    [Theory(DisplayName = "Gift receive should refuse a gift the player cannot receive, for ")]
    [InlineData("an unknown gift", "g00000009")]
    [InlineData("a gift already received", "g00000003")]
    public async Task Test3(string _, string giftId)
    {
        Given("a request for that gift");
        _receiveRequest.GiftIds = [giftId];

        When("I receive it");
        var response = await _httpClient.PostGameAsync("/api/gift/receive", _receiveRequest, Defaults.PlayerId);

        Then("I expect the following error and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "GiftNotFound", "This gift cannot be received.", $"The player has no gift {giftId} to receive.");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Gift receive should keep memory gem gifts in the box once the gem box is full")]
    public async Task Test4()
    {
        Given("two memory gem gifts and a gem box with room for one gem");
        _memoryGemLimit = 1;
        _player = _player! with
        {
            Gifts =
            [
                new GiftDataModel { GiftId = "g00000004", RewardType = 4, ItemId = 4001110001, ItemCount = 1, RegisteredAt = Defaults.UtcNowUnixSeconds - 60 },
                new GiftDataModel { GiftId = "g00000005", RewardType = 4, ItemId = 4001000001, ItemCount = 1, RegisteredAt = Defaults.UtcNowUnixSeconds - 60 },
            ],
        };
        _receiveRequest.GiftIds = ["g00000004", "g00000005"];

        When("I receive both gifts");
        var response = await _httpClient.PostGameAsync("/api/gift/receive", _receiveRequest, Defaults.PlayerId);

        Then("I expect the first gift received with its gem, and the second still waiting");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("gifts").EnumerateArray().Select(gift => gift.GetProperty("giftId").GetString()).Should().Equal("g00000004");
        body.GetProperty("reward").GetProperty("memoryGems").EnumerateArray().Single().GetProperty("masterMemoryGemId").GetInt64().Should().Be(4001110001);
        _player!.MemoryGems.Should().ContainSingle();
        _player.Gifts.Select(gift => gift.GiftId).Should().Equal("g00000005");
    }
}
