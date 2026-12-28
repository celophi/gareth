using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestCharacterGrowthMasterData;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserLinkLevelReceiveSpecification : IClassFixture<WebApplicationFactoryFixture>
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

    public UserLinkLevelReceiveSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        mocks.Database.MockPlayerStore(() => _player, saved => _player = saved);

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

    [Fact(DisplayName = "User link level receive should pay one identity's levels, including a new identity's level 1")]
    public async Task Test1()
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
}
