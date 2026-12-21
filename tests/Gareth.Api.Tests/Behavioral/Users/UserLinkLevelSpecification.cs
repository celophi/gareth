using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestCharacterGrowthMasterData;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserLinkLevelSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long HawkeyeIdentity = 600100021201;
    private const long DuffleIdentity = 600100011103;

    private readonly HttpClient _httpClient;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Characters = [Character("c00000003", StarFiveMasterId, rarity: 5)],
        CharacterSequence = 3,
        LinkLevels =
        [
            new LinkLevelDataModel { MasterIdentityId = HawkeyeIdentity, Exp = 30, Level = 3, ReceivedLevel = 1 },
            new LinkLevelDataModel { MasterIdentityId = DuffleIdentity, Exp = 10, Level = 2, ReceivedLevel = 2 },
        ],
    };

    public UserLinkLevelSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        mocks.Database
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);
        mocks.Database
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback((PlayerDataModel saved) => _player = saved)
            .ReturnsAsync(PlayerSave.Saved);

        var masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long id) => new CharacterMasterInfo(id, 3, 0, MasterIdentityId: id == StarFiveMasterId ? HawkeyeIdentity : 0));
        masterDataProviderMock
            .Setup(a => a.LinkLevelsOf(It.IsAny<long>()))
            .Returns((long identityId) =>
            [
                new(identityId, 1, 0, 420023000009),
                new(identityId, 2, 10, 420023000001),
                new(identityId, 3, 30, 420023000002),
            ]);
        masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId switch
            {
                420023000001 => [new(1, groupId, RewardType.Gem, 0, 50)],
                420023000002 => [new(2, groupId, RewardType.Talk, 0, 1)],
                _ => [new(3, groupId, RewardType.Item, 1010001, 4)],
            });

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "User link level receive all should pay each identity's levels since its last claim and send the claimed levels")]
    public async Task Test1()
    {
        When("I receive all with Hawkeye at level 3 claimed to 1, and Duffle claimed to its level 2");
        var response = await _httpClient.PostGameAsync(
            "/api/user/linklevel/receiveall", new TestDummyParameterRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect Hawkeye claimed to 3, the level 2 gems paid and the level 3 talk given nothing for");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("linkLevels").GetRawText().Should().Be(
            $$"""[{"masterIdentityId":{{HawkeyeIdentity}},"exp":30,"level":3,"receivedLevel":3,"isConfirmed":false}]""");
        body.GetProperty("reward").GetProperty("gems").GetRawText().Should().Be("""[{"chargeAmount":0,"freeAmount":50}]""");
        body.ShouldContainNoNulls();

        Then("I expect the claim and the gems saved");
        _player.LinkLevels.Single(level => level.MasterIdentityId == HawkeyeIdentity).ReceivedLevel.Should().Be(3);
        _player.Gems.Should().Be(50);
    }

    [Fact(DisplayName = "User link level receive should pay one identity's levels, including a new identity's level 1")]
    public async Task Test2()
    {
        Given("a player whose stored link levels are gone, so Hawkeye is new from the character the player owns");
        _player = _player with { LinkLevels = [] };

        When("I receive Hawkeye");
        var response = await _httpClient.PostGameAsync(
            "/api/user/linklevel/receive",
            new TestLinkLevelRequestViewModel { MasterIdentityId = HawkeyeIdentity, Hdr = Defaults.Hdr },
            Defaults.PlayerId);

        Then("I expect level 1 claimed and its items paid");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("linkLevel").GetRawText().Should().Be(
            $$"""{"masterIdentityId":{{HawkeyeIdentity}},"exp":0,"level":1,"receivedLevel":1,"isConfirmed":false}""");
        body.GetProperty("reward").GetProperty("items").GetRawText().Should().Be("""[{"masterItemId":1010001,"quantity":4}]""");
        _player.Items.Single().Should().Match<BalanceDataModel>(item => item.MasterId == 1010001 && item.Quantity == 4);
    }

    [Fact(DisplayName = "User link level sets should mark the identities sent as confirmed, and skip the rest")]
    public async Task Test3()
    {
        When("the game confirms Hawkeye, sends Duffle unconfirmed and an empty entry");
        var response = await _httpClient.PostGameAsync(
            "/api/user/linklevel/sets",
            new TestLinkLevelRequestViewModel
            {
                LinkLevels = [new(HawkeyeIdentity, 30, 3, 1, true), new(DuffleIdentity, 10, 2, 2, false), null],
                Hdr = Defaults.Hdr,
            },
            Defaults.PlayerId);

        Then("I expect only Hawkeye sent back and saved as confirmed");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("updatedLinkLevels").GetRawText().Should().Be(
            $$"""[{"masterIdentityId":{{HawkeyeIdentity}},"exp":30,"level":3,"receivedLevel":1,"isConfirmed":true}]""");
        _player.LinkLevels.Select(level => (level.MasterIdentityId, level.IsConfirmed)).Should().Equal(
            (DuffleIdentity, false), (HawkeyeIdentity, true));
    }

    [Fact(DisplayName = "User gets should send a link level for each owned identity with link levels, stored or new")]
    public async Task Test4()
    {
        Given("a player whose Duffle level is stored and who owns a Hawkeye with no stored level");
        _player = _player with { LinkLevels = [new LinkLevelDataModel { MasterIdentityId = DuffleIdentity, Exp = 10, Level = 2, ReceivedLevel = 2 }] };

        When("I get the user");
        var response = await _httpClient.PostGameAsync(
            "/api/user/gets", new TestUserGetsRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect Duffle as stored and Hawkeye new");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("linkLevels").EnumerateArray().Select(level => level.GetProperty("masterIdentityId").GetInt64())
            .Should().Equal(DuffleIdentity, HawkeyeIdentity);
    }
}
