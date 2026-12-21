using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Rankings;

public partial class RankingSpecification
{
    [Fact(DisplayName = "Event report should keep the reported player and send the report record")]
    public async Task Test3()
    {
        Given("a player who reports player 1000002");
        _request.TargetUserId = 1000002;

        When("I report them");
        var response = await PostAsync("/api/quest/event/report");

        Then("I expect the report sent back and saved");
        (await response.ReadGameJsonAsync()).GetProperty("eventReport").GetRawText().Should().Be(
            $$"""{"masterEventId":{{EventId}},"reportUserIds":[1000002],"lastReportedAt":{{Defaults.UtcNowUnixSeconds}}}""");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Rankings.Single().ReportedUserIds.Single() == 1000002)),
            Times.Once());
    }

    [Fact(DisplayName = "Event report should refuse a second report of the same player")]
    public async Task Test4()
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
}
