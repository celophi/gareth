using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestCharacterGrowthMasterData;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserLinkLevelSetsSpecification : IClassFixture<WebApplicationFactoryFixture>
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

    public UserLinkLevelSetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "User link level sets should mark the identities sent as confirmed, and skip the rest")]
    public async Task Test1()
    {
        When("the game confirms Hawkeye, sends Duffle unconfirmed and an empty entry");
        var response = await _httpClient.PostGameAsync(
            "/api/user/linklevel/sets",
            new TestLinkLevelRequestViewModel
            {
                LinkLevels =
                [
                    new() { MasterIdentityId = HawkeyeIdentity, Exp = 30, Level = 3, ReceivedLevel = 1, IsConfirmed = true },
                    new() { MasterIdentityId = DuffleIdentity, Exp = 10, Level = 2, ReceivedLevel = 2, IsConfirmed = false },
                    null,
                ],
                Hdr = Defaults.Hdr,
            },
            Defaults.PlayerId);

        Then("I expect only Hawkeye sent back and saved as confirmed");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestLinkLevelSetsResponseViewModel>();
        body.UpdatedLinkLevels.Should().Equal(
            new TestLinkLevelViewModel { MasterIdentityId = HawkeyeIdentity, Exp = 30, Level = 3, ReceivedLevel = 1, IsConfirmed = true });
        _player.LinkLevels.Select(level => (level.MasterIdentityId, level.IsConfirmed)).Should().Equal(
            (DuffleIdentity, false), (HawkeyeIdentity, true));
    }
}
