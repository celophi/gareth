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

public class FriendNearSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private readonly List<FriendshipDataModel> _friendships = Friendships();

    private readonly TestDummyParameterRequestViewModel _request = new() { Hdr = Defaults.Hdr };

    public FriendNearSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Friend near should ask for up to ten players closest to the player's rank, leaving out the player, friends and applications")]
    public async Task Test1()
    {
        When("I look for players near my rank 4");
        var response = await _httpClient.PostGameAsync("/api/friend/near", _request, Defaults.PlayerId);

        Then("I expect the players found, in the order found");
        await response.ShouldBeOkWithGameResponseAsync(new FriendProfilesResponseViewModel(
            0, [Profile(Hawk, "Hawk", 2, seenDaysAgo: 5), Profile(Lise, "Lise", 10, seenDaysAgo: 4)]));

        Then("I expect them asked near rank 4, without me, Riesz, Duran or Angela");
        _gameDatabaseProviderMock.Verify(
            a => a.ListSuggestedPlayerCardsAsync(It.Is<IReadOnlyCollection<long>>(excluded => IsEveryoneKnown(excluded)), 4, 10),
            Times.Once());
    }

    [Fact(DisplayName = "Friend near should ask for players near rank 1 when the player has no card yet")]
    public async Task Test2()
    {
        Given("my player is not stored yet");
        _players.RemoveAll(player => player.Number == Defaults.AccountNumber);

        When("I look for players near my rank");
        var response = await _httpClient.PostGameAsync("/api/friend/near", _request, Defaults.PlayerId);

        Then("I expect them asked near rank 1");
        response.ShouldBeOk();
        _gameDatabaseProviderMock.Verify(
            a => a.ListSuggestedPlayerCardsAsync(It.IsAny<IReadOnlyCollection<long>>(), 1, 10),
            Times.Once());
    }

    #region Helpers

    private static bool IsEveryoneKnown(IReadOnlyCollection<long> excluded) =>
        excluded.Order().SequenceEqual([Defaults.AccountNumber, Riesz, Duran, Angela]);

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
