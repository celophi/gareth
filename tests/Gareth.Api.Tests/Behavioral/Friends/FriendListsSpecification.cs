using Gareth.Api.Friends;
using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestFriends;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Friends;

public class FriendListsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private readonly List<FriendshipDataModel> _friendships = Friendships();

    private readonly TestDummyParameterRequestViewModel _request = new() { Hdr = Defaults.Hdr };

    public FriendListsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.SetUpFriends(() => _players, () => _friendships);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback((PlayerDataModel saved) => _players[_players.FindIndex(player => player.Number == saved.Number)] = saved)
            .ReturnsAsync(PlayerSave.Saved);

        var masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        masterDataProviderMock.SetUpCountedMission(MissionTypes.FriendCount);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Friend gets should list the player's friends and count them toward the friend missions")]
    public async Task Test1()
    {
        When("I open the friend list");
        var response = await _httpClient.PostGameAsync("/api/friend/gets", _request, Defaults.PlayerId);

        Then("I expect only Riesz, my one friend, with their profile");
        await response.ShouldBeOkWithGameResponseAsync(new FriendProfilesResponseViewModel(0, [Profile(Riesz, "Riesz", 5, seenDaysAgo: 1)]));

        Then("I expect the friend mission saved at one friend");
        Me().Missions.Should().ContainEquivalentOf(Record(CountedMissionId, 1, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Friend application received should list the applications waiting for the player's answer")]
    public async Task Test2()
    {
        When("I open the applications waiting for me");
        var response = await _httpClient.PostGameAsync("/api/friend/application/received", _request, Defaults.PlayerId);

        Then("I expect Duran's application with its id");
        await response.ShouldBeOkWithGameResponseAsync(new FriendApplicationsResponseViewModel(
            0, [new FriendApplicationStructViewModel(ReceivedId, Profile(Duran, "Duran", 40, seenDaysAgo: 2))]));
    }

    [Fact(DisplayName = "Friend application sent should list the player's own applications still waiting")]
    public async Task Test3()
    {
        When("I open the applications I sent");
        var response = await _httpClient.PostGameAsync("/api/friend/application/sent", _request, Defaults.PlayerId);

        Then("I expect my application to Angela");
        await response.ShouldBeOkWithGameResponseAsync(new FriendApplicationsResponseViewModel(
            0, [new FriendApplicationStructViewModel(SentId, Profile(Angela, "Angela", 3, seenDaysAgo: 3))]));
    }

    [Fact(DisplayName = "Friend near should ask for up to ten players closest to the player's rank, leaving out the player, friends and applications")]
    public async Task Test4()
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

    [Fact(DisplayName = "Friend recommend should ask for up to ten players seen most recently, leaving out the player, friends and applications")]
    public async Task Test5()
    {
        When("I look at the recommended players");
        var response = await _httpClient.PostGameAsync("/api/friend/recommend", _request, Defaults.PlayerId);

        Then("I expect the players found, in the order found");
        await response.ShouldBeOkWithGameResponseAsync(new FriendProfilesResponseViewModel(
            0, [Profile(Hawk, "Hawk", 2, seenDaysAgo: 5), Profile(Lise, "Lise", 10, seenDaysAgo: 4)]));

        Then("I expect them asked without a rank, and without me, Riesz, Duran or Angela");
        _gameDatabaseProviderMock.Verify(
            a => a.ListSuggestedPlayerCardsAsync(It.Is<IReadOnlyCollection<long>>(excluded => IsEveryoneKnown(excluded)), null, 10),
            Times.Once());
    }

    [Fact(DisplayName = "Friend search should find another player by user id")]
    public async Task Test6()
    {
        When("I search for Hawk's player ID");
        var response = await SearchAsync(UserIdOf(Hawk));

        Then("I expect Hawk's profile");
        await response.ShouldBeOkWithGameResponseAsync(new FriendSearchResponseViewModel(0, Profile(Hawk, "Hawk", 2, seenDaysAgo: 5)));
    }

    [Theory(DisplayName = "Friend search should refuse with the game's player not found code when the id is ")]
    [InlineData(1000001)]
    [InlineData(1000099)]
    [InlineData(42)]
    public async Task Test7(long targetUserId)
    {
        When("I search for my own id, an unused one, or one that is not a player id");
        var response = await SearchAsync(targetUserId);

        Then("I expect the search refused");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendPlayerNotFound",
            "No other player has this user id, or they are not a friend.",
            $"No other player has user id {targetUserId}.");
    }

    [Fact(DisplayName = "Friend profiles should show the title on the player's selected party")]
    public async Task Test8()
    {
        Given("Hawk shows a title on their second party, which is selected");
        var hawk = _players.FindIndex(player => player.Number == Hawk);
        _players[hawk] = _players[hawk] with
        {
            Parties = [new PartyDataModel { PartyId = 1 }, new PartyDataModel { PartyId = 2, MasterUserTitleId = TitleId }],
            SelectedPartyId = 2,
        };

        When("I search for Hawk");
        var response = await SearchAsync(UserIdOf(Hawk));

        Then("I expect the title on Hawk's profile");
        (await response.ReadGameJsonAsync()).GetProperty("userProfile").GetProperty("masterUserTitleId").GetInt64().Should().Be(TitleId);
    }

    [Fact(DisplayName = "Friend near should ask for players near rank 1 when the player has no card yet")]
    public async Task Test9()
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

    [Fact(DisplayName = "Home update should count the player's friends toward the friend missions, so a friend who accepted elsewhere counts at once")]
    public async Task Test10()
    {
        Given("Riesz accepted my application while I was away, and my friend mission was not counted yet");
        _players[_players.IndexOf(Me())] = Me() with { Missions = [] };

        When("I come back to the home screen");
        var response = await _httpClient.PostGameAsync("/api/home/update", _request, Defaults.PlayerId);

        Then("I expect Duran's application on the badge and the friend mission saved at one friend");
        response.ShouldBeOk();
        (await response.ReadGameJsonAsync()).GetProperty("receiveFriendApplicationsCount").GetInt32().Should().Be(1);
        Me().Missions.Should().ContainEquivalentOf(Record(CountedMissionId, 1, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Home update should save nothing on a later visit the same day when no friend has come or gone")]
    public async Task Test11()
    {
        Given("I already came back to the home screen once today, which counted Riesz, my one friend");
        (await _httpClient.PostGameAsync("/api/home/update", _request, Defaults.PlayerId)).ShouldBeOk();
        _gameDatabaseProviderMock.Invocations.Clear();

        When("I come back to the home screen again");
        var response = await _httpClient.PostGameAsync("/api/home/update", _request, Defaults.PlayerId);

        Then("I expect the home screen answered without saving my player");
        response.ShouldBeOk();
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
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

    private PlayerDataModel Me() => _players.Single(player => player.Number == Defaults.AccountNumber);

    private Task<HttpResponseMessage> SearchAsync(long targetUserId) => _httpClient.PostGameAsync(
        "/api/friend/search", new TestFriendTargetRequestViewModel { TargetUserId = targetUserId, Hdr = Defaults.Hdr }, Defaults.PlayerId);

    #endregion
}
