using Gareth.Api.Tests.TestModels.Friends;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestFriends;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Friends;

public class FriendApplicationReceivedSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private readonly List<FriendshipDataModel> _friendships = Friendships();

    private readonly TestDummyParameterRequestViewModel _request = new() { Hdr = Defaults.Hdr };

    public FriendApplicationReceivedSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.SetUpFriends(() => _players, () => _friendships);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback((PlayerDataModel saved) => _players[_players.FindIndex(player => player.Number == saved.Number)] = saved)
            .ReturnsAsync(DocumentSave.Saved);

        var masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        masterDataProviderMock.SetUpCountedMission(MissionTypes.FriendCount);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Friend application received should list the applications waiting for the player's answer")]
    public async Task Test1()
    {
        When("I open the applications waiting for me");
        var response = await _httpClient.PostGameAsync("/api/friend/application/received", _request, Defaults.PlayerId);

        Then("I expect Duran's application with its id");
        await response.ShouldBeOkWithGameResponseAsync(new TestFriendApplicationsResponseViewModel
        {
            Code = 0,
            Applications =
            [
                new TestFriendApplicationViewModel { ApplicationId = ReceivedId, UserProfile = Profile(Duran, "Duran", 40, seenDaysAgo: 2) },
            ],
        });
    }

    #region Helpers

    private static TestUserProfileViewModel Profile(long number, string name, int rank, int seenDaysAgo) => new()
    {
        UserId = UserIdOf(number),
        Name = name,
        Rank = new TestUserRankViewModel { Exp = rank * 100, Level = rank },
        FavoriteMasterCharacterId = 600100000000 + number,
        MasterUserTitleId = 0,
        LoginAt = Defaults.UtcNow.AddDays(-seenDaysAgo).ToUnixTimeSeconds(),
        RegisteredAt = DateTimeOffset.FromUnixTimeSeconds(Defaults.RegisteredAtUnixSeconds).ToUnixTimeSeconds(),
        LastUpdatedAt = Defaults.UtcNow.AddDays(-seenDaysAgo).ToUnixTimeSeconds(),
    };

    #endregion
}
