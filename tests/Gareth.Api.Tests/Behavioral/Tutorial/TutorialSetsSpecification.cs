using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Tutorial;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Tutorial;

public class TutorialSetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestTutorialSetsRequestViewModel _request = new()
    {
        Tutorials = [new(14001000001), new(14001000002)],
    };

    public TutorialSetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Tutorial sets should echo the completed tutorials with an empty reward")]
    public async Task Test1()
    {
        When("I complete two tutorials");
        var response = await SetTutorialsAsync();

        Then("I expect the same tutorials back and no reward");
        await response.ShouldBeOkWithGameResponseAsync(new TutorialSetsResponseViewModel(
            0,
            [new TutorialStructViewModel(14001000001), new TutorialStructViewModel(14001000002)],
            RewardStructViewModel.Empty));
    }

    [Fact(DisplayName = "Tutorial sets should add the new tutorials to the ones the player completed before, once each")]
    public async Task Test2()
    {
        Given("the player completed the first tutorial before");
        _player = _player! with { CompletedTutorialIds = [14001000001] };

        When("I complete the first and second tutorials");
        await SetTutorialsAsync();

        Then("I expect the player to have been saved with each tutorial once, in completion order");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.CompletedTutorialIds.SequenceEqual(new long[] { 14001000001, 14001000002 }))),
            Times.Once());
    }

    [Fact(DisplayName = "Tutorial sets should complete nothing and echo nothing when the client sends no tutorials")]
    public async Task Test3()
    {
        Given("the client sends no tutorials field");
        _request.Tutorials = null;

        When("I complete the tutorials");
        var response = await SetTutorialsAsync();

        Then("I expect an empty tutorial list");
        var body = await response.ReadGameContentAsAsync<TutorialSetsResponseViewModel>();
        body.UpdatedTutorials.Should().BeEmpty();

        Then("I expect the player to have been saved with no tutorials");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.CompletedTutorialIds.Count == 0)),
            Times.Once());
    }

    [Fact(DisplayName = "Tutorial sets should return bad request when no player has the user id")]
    public async Task Test4()
    {
        Given("no player has the user id");
        _player = default;

        When("I complete two tutorials");
        var response = await SetTutorialsAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    #region Helpers

    private Task<HttpResponseMessage> SetTutorialsAsync() =>
        _httpClient.PostGameAsync("/api/tutorial/sets", _request, Defaults.PlayerId);

    #endregion
}
