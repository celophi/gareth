using Gareth.Api.Tests.TestModels.Abysses;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Abysses;

public class AbyssStartSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long AbyssId = 900100000002;
    private const long EpisodeId = 200000041010;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Gems = 1000,
    };

    private readonly TestAbyssRequestViewModel _request = new() { MasterAbyssId = AbyssId, Hdr = Defaults.Hdr };

    public AbyssStartSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.FindAbyss(AbyssId))
            .Returns(new AbyssMasterInfo(AbyssId, EpisodeId, 100, 10, 2, 5, 2, ReleaseWindow.Always));
        _masterDataProviderMock
            .Setup(a => a.AbyssRecoveryPriceOf(It.IsAny<int>()))
            .Returns((int sortOrder) => sortOrder * 100);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Abyss start should use a try and send the run and the tries, in the game's field names, when the player has never entered")]
    public async Task Test1()
    {
        When("I enter the abyss");
        var response = await PostAsync("/api/abyss/start");

        Then("I expect a run on the first floor, at the first stage, with one try used");
        var body = await response.ReadGameContentAsAsync<TestAbyssStartResponseViewModel>();
        body.Should().Be(
            new TestAbyssStartResponseViewModel
            {
                Code = 0,
                Abyss = new()
                {
                    MasterAbyssId = AbyssId,
                    IsChallenging = true,
                    IsSectionStarted = true,
                    ClearedSectionQuestNumber = 0,
                    BossDamage = 0,
                    QuestStage = 1,
                    MaxMasterQuestChapterId = 0,
                    CursorMasterQuestChapterId = 0,
                    AbyssStartedAt = Defaults.UtcNowUnixSeconds,
                },
                AbyssTicket = new()
                {
                    MasterAbyssId = AbyssId,
                    ChallengeCount = 1,
                    RecoveryChallengeCount = 0,
                    DailyRecoveryChallengeCount = 0,
                    LastChallengedAt = Defaults.UtcNowUnixSeconds,
                    LastRecoveredAt = 0,
                },
            });

        Then("I expect it saved");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Abysses.Count == 1 && player.Abysses[0].IsChallenging && player.Abysses[0].ChallengeCount == 1)),
            Times.Once());
    }

    [Fact(DisplayName = "Abyss start should refuse a new run when both of today's tries are used")]
    public async Task Test2()
    {
        Given("two tries used today, and no run going");
        _player = _player with { Abysses = [Abyss() with { ChallengeCount = 2, LastChallengedAt = Defaults.UtcNowUnixSeconds }] };

        When("I enter the abyss");
        var response = await PostAsync("/api/abyss/start");

        Then("I expect no tries left");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AbyssNoChallengeLeft", "No tries are left for this abyss today.", $"No tries are left for abyss {AbyssId} today.");
    }

    [Fact(DisplayName = "Abyss start should refuse an abyss that doesn't exist")]
    public async Task Test3()
    {
        Given("an abyss that doesn't exist");
        _request.MasterAbyssId = 900199999999;

        When("I call it");
        var response = await PostAsync("/api/abyss/start");

        Then("I expect the abyss not found");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AbyssNotFound", "This abyss does not exist or is not open.", "Abyss 900199999999 doesn't exist or isn't open.");
    }

    #region Helpers

    private static AbyssDataModel Abyss() => new() { MasterAbyssId = AbyssId, QuestStage = 1 };

    private Task<HttpResponseMessage> PostAsync(string path) => _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

    #endregion
}
