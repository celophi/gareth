using Gareth.Api.Tests.TestModels.Rankings;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Rankings;

public class QuestEventReportSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long EventId = 320000001001;
    private const long EpisodeId = 200000032001;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        Name = "Rina",
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly List<PlayerDataModel> _others = [];

    private readonly TestRankingRequestViewModel _request = new()
    {
        MasterEventId = EventId,
        MasterQuestEpisodeId = EpisodeId,
        Hdr = Defaults.Hdr,
    };

    public QuestEventReportSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);
        _gameDatabaseProviderMock
            .Setup(a => a.ListRankedPlayersAsync(It.IsAny<long>()))
            .ReturnsAsync(() => [_player, .. _others]);

        var rankingEvent = new EventMasterInfo(EventId, EpisodeId, EventMasterInfo.RankingType, false, ReleaseWindow.Always, ReleaseWindow.Never);
        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.Setup(a => a.Events()).Returns([rankingEvent]);
        _masterDataProviderMock.Setup(a => a.FindEvent(EventId)).Returns(rankingEvent);
        _masterDataProviderMock.Setup(a => a.EventOfEpisode(EpisodeId)).Returns(rankingEvent);
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 5, 0));

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest event report should keep the reported player and send the report record")]
    public async Task Test1()
    {
        Given("a player who reports player 1000002");
        _request.TargetUserId = 1000002;

        When("I report them");
        var response = await PostAsync("/api/quest/event/report");

        Then("I expect the report sent back and saved");
        (await response.ReadGameContentAsAsync<TestEventReportResponseViewModel>()).EventReport.Should().BeEquivalentTo(
            new TestEventReportViewModel { MasterEventId = EventId, ReportUserIds = [1000002], LastReportedAt = Defaults.UtcNowUnixSeconds });
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Rankings.Single().ReportedUserIds.Single() == 1000002)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest event report should refuse a second report of the same player")]
    public async Task Test2()
    {
        Given("a player who already reported player 1000002");
        _player = _player with { Rankings = [new RankingDataModel { MasterEventId = EventId, ReportedUserIds = [1000002] }] };
        _request.TargetUserId = 1000002;

        When("I report them again");
        var response = await PostAsync("/api/quest/event/report");

        Then("I expect the report refused");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "RankingReportRepeated", "This player was already reported in this event.", $"Player 1000002 was already reported in event {EventId}.");
    }

    #region Helpers

    private Task<HttpResponseMessage> PostAsync(string path) => _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

    #endregion
}
