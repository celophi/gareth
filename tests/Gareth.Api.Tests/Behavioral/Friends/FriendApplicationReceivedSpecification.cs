using Gareth.Api.Friends;
using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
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
        await response.ShouldBeOkWithGameResponseAsync(new FriendApplicationsResponseViewModel(
            0, [new FriendApplicationStructViewModel(ReceivedId, Profile(Duran, "Duran", 40, seenDaysAgo: 2))]));
    }

    #region Helpers

    private static UserProfileStructViewModel Profile(long number, string name, int rank, int seenDaysAgo) => new(
        UserIdOf(number),
        name,
        new UserRankStructViewModel(rank * 100, rank),
        600100000000 + number,
        0,
        GameTime.Of(Defaults.UtcNow.AddDays(-seenDaysAgo)),
        GameTime.Of(DateTimeOffset.FromUnixTimeSeconds(Defaults.RegisteredAtUnixSeconds)),
        GameTime.Of(Defaults.UtcNow.AddDays(-seenDaysAgo)));

    #endregion
}
