using Gareth.Api.Home;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Home;

public class HomeUpdateSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        Name = "Quilta",
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestDummyParameterRequestViewModel _request = new()
    {
        DummyParameter = 0,
        Hdr = Defaults.Hdr,
    };

    public HomeUpdateSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    #region Helpers

    private Task<HttpResponseMessage> UpdateHomeAsync() =>
        _httpClient.PostGameAsync("/api/home/update", _request, Defaults.PlayerId);

    #endregion
}
