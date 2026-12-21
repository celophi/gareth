using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserUpdateSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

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
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);

        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

        _responseSigningProviderMock = webApplicationFactory.Mock<IResponseSigningProvider>();
        _responseSigningProviderMock
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);

        _timeProviderMock = webApplicationFactory.Mock<TimeProvider>();
        _timeProviderMock
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "User update should change the name, comment, gender and favorite character and return the new status")]
    public async Task Test1()
    {
        When("I update the user");
        var response = await UpdateUserAsync();

        Then("I expect the new profile in the status, the parties, the avatar support party and empty lists");
        await response.ShouldBeOkWithGameResponseAsync(new UserUpdateResponseViewModel(
            0,
            ExpectedViewModels.StarterUserStatus("Rion", "on my way", 2, favoriteMasterCharacterId: 600210305001),
            ExpectedViewModels.StarterParties(),
            ExpectedViewModels.StarterMultiParties(),
            [ExpectedViewModels.StarterSupportParty()],
            RewardStructViewModel.Empty));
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
        var body = await response.ReadGameContentAsAsync<UserUpdateResponseViewModel>();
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

    #region Helpers

    private Task<HttpResponseMessage> UpdateUserAsync() =>
        _httpClient.PostGameAsync("/api/user/update", _request, Defaults.PlayerId);

    #endregion
}
