using Gareth.Api.Quests;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Protocol;

public class PlayerSaveSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        QuestBattle = new QuestBattleDataModel { MasterQuestChapterId = 210010000105 },
    };

    private readonly TestUserGetsRequestViewModel _request = new() { Hdr = Defaults.Hdr };

    public PlayerSaveSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "A game request should save the player with the version it read")]
    public async Task Test1()
    {
        Given("a player read at version 7");
        _player = _player with { Version = 7 };

        When("I cancel the quest");
        var response = await CancelQuestAsync();

        Then("I expect the save to name version 7");
        await response.ShouldBeOkWithGameResponseAsync(new QuestCancelResponseViewModel(0));
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Version == 7)), Times.Once());
    }

    [Fact(DisplayName = "A game request should load the player again and save when another request saved it in between")]
    public async Task Test2()
    {
        Given("a save that clashes once, then goes through");
        _gameDatabaseProviderMock
            .SetupSequence(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .ReturnsAsync(PlayerSave.Conflict)
            .ReturnsAsync(PlayerSave.Saved);

        When("I cancel the quest");
        var response = await CancelQuestAsync();

        Then("I expect the request answered, after loading and saving the player twice");
        await response.ShouldBeOkWithGameResponseAsync(new QuestCancelResponseViewModel(0));
        _gameDatabaseProviderMock.Verify(a => a.GetPlayerByNumberAsync(Defaults.AccountNumber), Times.Exactly(2));
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Exactly(2));
    }

    [Fact(DisplayName = "A game request should be refused when the player's save clashes three times in a row")]
    public async Task Test3()
    {
        Given("a save that always clashes");
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .ReturnsAsync(PlayerSave.Conflict);

        When("I cancel the quest");
        var response = await CancelQuestAsync();

        Then("I expect the response to be the following error, after three tries");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerChangedConcurrently",
            "The player was changed by another request. Try again.",
            "Player 1 was saved by another request 3 times in a row.");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Exactly(3));
    }

    #region Helpers

    private Task<HttpResponseMessage> CancelQuestAsync() =>
        _httpClient.PostGameAsync("/api/quest/cancel", _request, Defaults.PlayerId);

    #endregion
}
