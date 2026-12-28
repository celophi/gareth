using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserUpdateSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        Name = "Quilta",
        Comment = "hello",
        Gender = 1,
        FavoriteMasterCharacterId = 600211101001,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestUserUpdateRequestViewModel _request = new()
    {
        Name = "Rion",
        Comment = "on my way",
        Gender = 2,
        Language = 2,
        FavoriteMasterCharacterId = 600210305001,
        Hdr = Defaults.Hdr,
    };

    public UserUpdateSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();

        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "User update should change the name, comment, gender and favorite character and return the new status")]
    public async Task Test1()
    {
        When("I update the user");
        var response = await UpdateUserAsync();

        Then("I expect the new profile in the status, the parties, the avatar support party and empty lists");
        await response.ShouldBeOkWithGameResponseAsync(new TestUserUpdateResponseViewModel
        {
            Code = 0,
            UserStatus = ExpectedViewModels.StarterUserStatus("Rion", "on my way", 2, favoriteMasterCharacterId: 600210305001),
            Parties = ExpectedViewModels.StarterParties(),
            MultiParties = ExpectedViewModels.StarterMultiParties(),
            SupportParties = [ExpectedViewModels.StarterSupportParty()],
            Reward = ExpectedViewModels.NoReward,
        });
    }

    [Fact(DisplayName = "User update should save the new profile")]
    public async Task Test2()
    {
        When("I update the user");
        await UpdateUserAsync();

        Then("I expect the player to have been saved with the new profile");
        var expected = _player! with { Name = "Rion", Comment = "on my way", Gender = 2, FavoriteMasterCharacterId = 600210305001 };
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(ItShould.Be(
                expected,
                options => options
                    .Including(player => player.Name)
                    .Including(player => player.Comment)
                    .Including(player => player.Gender)
                    .Including(player => player.FavoriteMasterCharacterId))),
            Times.Once());
    }

    [Fact(DisplayName = "User update should keep every profile field the client leaves out")]
    public async Task Test3()
    {
        Given("the client sends only a language");
        _request.Name = null;
        _request.Comment = null;
        _request.Gender = null;
        _request.FavoriteMasterCharacterId = null;

        When("I update the user");
        var response = await UpdateUserAsync();

        Then("I expect the old profile");
        var body = await response.ReadGameContentAsAsync<TestUserUpdateResponseViewModel>();
        body.UserStatus.Should().BeEquivalentTo(
            ExpectedViewModels.StarterUserStatus("Quilta", "hello", 1, favoriteMasterCharacterId: 600211101001));
    }

    [Fact(DisplayName = "User update should return bad request when no player has the user id")]
    public async Task Test4()
    {
        Given("no player has the user id");
        _player = default;

        When("I update the user");
        var response = await UpdateUserAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    [Fact(DisplayName = "User update should send the power of each party, co-op party and support ally worked out from the game's stats")]
    public async Task Test5()
    {
        Given("the player turns female, and the female avatar has 1,800 HP in the game data");
        _masterDataProviderMock.SetUpPower(600211102001, 1800);

        When("I update the user");
        var response = await UpdateUserAsync();

        Then("I expect the avatar to show 1,800 power in party one, co-op party one and every support slot");
        var body = await response.ReadGameContentAsAsync<TestUserUpdateResponseViewModel>();
        body.Parties[0].Slots[0].MainScore.Should().Be(1800);
        body.Parties[0].Score.Should().Be(1800);
        body.MultiParties[0].Score.Should().Be(1800);
        body.SupportParties.Single().Slots.Should().OnlyContain(slot => slot.Score == 1800);
    }

    #region Helpers

    private Task<HttpResponseMessage> UpdateUserAsync() =>
        _httpClient.PostGameAsync("/api/user/update", _request, Defaults.PlayerId);

    #endregion
}
