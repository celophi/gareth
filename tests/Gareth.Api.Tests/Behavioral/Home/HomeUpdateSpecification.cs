using Gareth.Api.Home;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Home;

public class HomeUpdateSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        Name = "Quilta",
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private List<FriendshipDataModel> _friendships = [];

    private readonly TestDummyParameterRequestViewModel _request = new()
    {
        DummyParameter = 0,
        Hdr = Defaults.Hdr,
    };

    public HomeUpdateSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;

        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);
        _gameDatabaseProviderMock
            .Setup(a => a.ListFriendshipsAsync(Defaults.AccountNumber))
            .ReturnsAsync(() => _friendships);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Home update should return the player's status and no gifts, missions or friend applications")]
    public async Task Test1()
    {
        When("I update the home screen");
        var response = await UpdateHomeAsync();

        Then("I expect the player's status and empty lists");
        await response.ShouldBeOkWithGameResponseAsync(new HomeUpdateResponseViewModel(
            0,
            ExpectedViewModels.StarterUserStatus("Quilta"),
            [],
            [],
            0));
    }

    [Fact(DisplayName = "Home update should return bad request when no player has the user id")]
    public async Task Test2()
    {
        Given("no player has the user id");
        _player = default;

        When("I update the home screen");
        var response = await UpdateHomeAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    [Fact(DisplayName = "Home update should count the friend applications waiting for the player's answer")]
    public async Task Test3()
    {
        Given("two applications to me, one from me and one friendship");
        _friendships =
        [
            Friendship("a", 7, Defaults.AccountNumber, approvedAt: null),
            Friendship("b", 8, Defaults.AccountNumber, approvedAt: null),
            Friendship("c", Defaults.AccountNumber, 9, approvedAt: null),
            Friendship("d", 10, Defaults.AccountNumber, approvedAt: Defaults.RegisteredAtUnixSeconds),
        ];

        When("I update the home screen");
        var response = await UpdateHomeAsync();

        Then("I expect the two waiting for me counted for the badge");
        response.ShouldBeOk();
        (await response.ReadGameJsonAsync()).GetProperty("receiveFriendApplicationsCount").GetInt32().Should().Be(2);
    }

    #region Helpers

    private static FriendshipDataModel Friendship(string id, long applicant, long target, long? approvedAt) => new()
    {
        Id = id,
        Pair = $"{Math.Min(applicant, target)}:{Math.Max(applicant, target)}",
        Applicant = applicant,
        Target = target,
        AppliedAt = Defaults.RegisteredAtUnixSeconds,
        ApprovedAt = approvedAt,
    };

    private Task<HttpResponseMessage> UpdateHomeAsync() =>
        _httpClient.PostGameAsync("/api/home/update", _request, Defaults.PlayerId);

    #endregion
}
