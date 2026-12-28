using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserExtendsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long GiftedMasterCharacterId = 600200001001;
    private const long GiftedWeaponId = 3201000099;
    private const long OverPossessionReasonId = 430000000001;
    private const long TicketId = 1080002;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private long _characterLimit = 4;
    private const long MemoryGemLimit = 0;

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

    private readonly TestUserExtendsRequestViewModel _extendsRequest = new()
    {
        UserExtendsType = 1,
        Hdr = Defaults.Hdr,
    };

    public UserExtendsSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "User extends should add room for five characters for 20 gems")]
    public async Task Test1()
    {
        When("I extend the character box");
        var response = await _httpClient.PostGameAsync("/api/user/extends", _extendsRequest, Defaults.PlayerId);

        Then("I expect one extension in the status and 80 gems left");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestUserExtendsResponseViewModel>();
        body.UserStatus.ExtendCharacterCount.Should().Be(1);
        body.Gem.Should().Be(new TestGemViewModel { ChargeAmount = 0, FreeAmount = 80 });
        _player!.ExtendCharacterCount.Should().Be(1);
        _player.Gems.Should().Be(80);
    }

    [Fact(DisplayName = "User extends should refuse to extend the character box past its largest size")]
    public async Task Test2()
    {
        Given("a box of 9 characters, the largest");
        _characterLimit = 9;

        When("I extend the character box");
        var response = await _httpClient.PostGameAsync("/api/user/extends", _extendsRequest, Defaults.PlayerId);

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PossessionExtendLimitReached", "This box cannot be extended any further.", "The character box holds 9, which is the most it can hold.");
    }

    [Fact(DisplayName = "User extends should refuse a box type the game does not have")]
    public async Task Test3()
    {
        Given("a request for box type 4");
        _extendsRequest.UserExtendsType = 4;

        When("I extend it");
        var response = await _httpClient.PostGameAsync("/api/user/extends", _extendsRequest, Defaults.PlayerId);

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PossessionExtendInvalid", "This box cannot be extended.", "There is no box of type 4.");
    }

    [Fact(DisplayName = "User extends should refuse to extend without the gems")]
    public async Task Test4()
    {
        Given("a player with 19 gems");
        _player = _player! with { Gems = 19 };

        When("I extend the character box");
        var response = await _httpClient.PostGameAsync("/api/user/extends", _extendsRequest, Defaults.PlayerId);

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "GemsInsufficient", "The player does not have enough gems.", "Extending the character box costs 20 gems; the player has 19.");
    }
}
