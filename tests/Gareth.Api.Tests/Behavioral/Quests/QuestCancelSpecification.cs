using Gareth.Api.Quests;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestCancelSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long ChapterId = 210010000105;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        QuestBattle = new QuestBattleDataModel { MasterQuestChapterId = ChapterId, ContinueCount = 1 },
    };

    private readonly TestUserGetsRequestViewModel _request = new() { Hdr = Defaults.Hdr };

    public QuestCancelSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Theory(DisplayName = "Quest cancel should end the battle in progress and answer with no fields when ")]
    [InlineData("a battle is in progress", true)]
    [InlineData("no battle is in progress", false)]
    public async Task Test1(string _, bool inBattle)
    {
        Given("that player");
        _player = _player with { QuestBattle = inBattle ? _player.QuestBattle : null };

        When("I cancel the quest");
        var response = await _httpClient.PostGameAsync("/api/quest/cancel", _request, Defaults.PlayerId);

        Then("I expect an empty answer");
        await response.ShouldBeOkWithGameResponseAsync(new QuestCancelResponseViewModel(0));

        Then("I expect the player saved with no battle");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.QuestBattle == null)),
            Times.Once());
    }
}
