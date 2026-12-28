using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestContinueSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long ChapterId = 210010000105;
    private const int ContinueGems = 50;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Gems = 120,
        QuestBattle = new QuestBattleDataModel { MasterQuestChapterId = ChapterId },
    };

    private QuestChapterMasterInfo _questChapter = new(ChapterId, 2100100001, 10, 1, 10, 300, 0, 0, 0, 0)
    {
        CanContinue = true,
        MaxContinueCount = 3,
        ContinueGemAmount = ContinueGems,
    };

    private readonly TestUserGetsRequestViewModel _request = new() { Hdr = Defaults.Hdr };

    public QuestContinueSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns((long masterQuestChapterId) => masterQuestChapterId == ChapterId
                ? _questChapter
                : new QuestChapterMasterInfo(masterQuestChapterId, 0, 0, 0, 0, 0, 0, 0, 0, 0));

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest continue should charge the chapter's gems, count the continue, and send the continues left and the gems")]
    public async Task Test1()
    {
        When("I continue the battle in progress");
        var response = await ContinueAsync();

        Then("I expect two continues left and 70 gems");
        await response.ShouldBeOkWithGameResponseAsync(new TestQuestContinueResponseViewModel
        {
            Code = 0,
            RemainingContinueCount = 2,
            Gem = new TestGemViewModel { ChargeAmount = 0, FreeAmount = 70 },
        });

        Then("I expect the gems and the continue saved on the battle");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Gems == 70 && player.QuestBattle!.MasterQuestChapterId == ChapterId && player.QuestBattle.ContinueCount == 1)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest continue should send no continues left after the chapter's last one")]
    public async Task Test2()
    {
        Given("a battle continued twice");
        _player = _player with { QuestBattle = new QuestBattleDataModel { MasterQuestChapterId = ChapterId, ContinueCount = 2 } };

        When("I continue it a third time");
        var response = await ContinueAsync();

        Then("I expect none left");
        var body = await response.ReadGameContentAsAsync<TestQuestContinueResponseViewModel>();
        body.RemainingContinueCount.Should().Be(0);
    }

    [Theory(DisplayName = "Quest continue should refuse ")]
    [InlineData("a player with no battle in progress", false, 0, true, 120, "QuestNotInProgress", "The player has no battle in progress.", "There is no battle in progress to continue.")]
    [InlineData("a battle that used every continue", true, 3, true, 120, "QuestContinueUnavailable", "This battle cannot be continued any more.", "Chapter 210010000105 allows 3 continues; 3 were used.")]
    [InlineData("a chapter that cannot be continued", true, 0, false, 120, "QuestContinueUnavailable", "This battle cannot be continued any more.", "Chapter 210010000105 allows 0 continues; 0 were used.")]
    [InlineData("a player without the gems", true, 0, true, 49, "GemsInsufficient", "The player does not have enough gems.", "Continuing chapter 210010000105 costs 50 gems; the player has 49.")]
    public async Task Test3(
        string _, bool inBattle, int continues, bool canContinue, int gems, string errorType, string title, string detail)
    {
        Given("that player and chapter");
        _player = _player with
        {
            Gems = gems,
            QuestBattle = inBattle ? new QuestBattleDataModel { MasterQuestChapterId = ChapterId, ContinueCount = continues } : null,
        };
        _questChapter = _questChapter with { CanContinue = canContinue };

        When("I continue");
        var response = await ContinueAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(errorType, title, detail);

        Then("I expect nothing to have been saved");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Quest continue should record the spend in the usage log, with a reason the player can read")]
    public async Task Test4()
    {
        When("I continue the battle in progress");
        var response = await ContinueAsync();

        Then("I expect the continue to succeed");
        response.ShouldHaveStatusCode(System.Net.HttpStatusCode.OK);

        Then("I expect the chapter's gems saved as the newest spend, at the current time");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.GemSpends.SequenceEqual(new[]
                {
                    new GemSpendDataModel { Amount = ContinueGems, Purpose = "A continue in a quest", SpentAt = Defaults.UtcNowUnixSeconds },
                }))),
            Times.Once());
    }

    #region Helpers

    private Task<HttpResponseMessage> ContinueAsync() =>
        _httpClient.PostGameAsync("/api/quest/continue", _request, Defaults.PlayerId);

    #endregion
}
