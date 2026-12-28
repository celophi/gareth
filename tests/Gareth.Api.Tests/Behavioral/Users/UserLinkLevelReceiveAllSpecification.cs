using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestCharacterGrowthMasterData;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserLinkLevelReceiveAllSpecification : IClassFixture<WebApplicationFactoryFixture>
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

    public UserLinkLevelReceiveAllSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "User link level receive all should pay each identity's levels since its last claim and send the claimed levels")]
    public async Task Test1()
    {
        When("I receive all with Hawkeye at level 3 claimed to 1, and Duffle claimed to its level 2");
        var response = await _httpClient.PostGameAsync(
            "/api/user/linklevel/receiveall", new TestDummyParameterRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect Hawkeye claimed to 3, the level 2 gems paid and the level 3 talk given nothing for");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestLinkLevelReceiveAllResponseViewModel>();
        body.LinkLevels.Should().Equal(
            new TestLinkLevelViewModel { MasterIdentityId = HawkeyeIdentity, Exp = 30, Level = 3, ReceivedLevel = 3, IsConfirmed = false });
        body.Reward.Gems.Should().Equal(new TestGemViewModel { ChargeAmount = 0, FreeAmount = 50 });
        await response.ShouldContainNoNullsAsync();

        Then("I expect the claim and the gems saved");
        _player.LinkLevels.Single(level => level.MasterIdentityId == HawkeyeIdentity).ReceivedLevel.Should().Be(3);
        _player.Gems.Should().Be(50);
    }
}
