using System.Text.Json.Nodes;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Quests;

public partial class QuestFinishSpecification
{
    private const long RankingEventId = 320000001001;
    private const long RivalNumber = 2;
    private const long RivalUserId = 1000002;

    [Fact(DisplayName = "Quest finish should record a ranked score and send the rank, the score and the player just above")]
    public async Task Test52()
    {
        Given("a ranked event for the episode, a rival with 30,000, and a ranked score of 23,214");
        SetUpRankingEvent();
        _request.RankingScoreDetail = JsonNode.Parse(
            """{"totalScore":23214,"scorePoint":18000,"clearBonusPoint":2000,"timeBonusPoint":3214,"enemyTotalDamage":90000,"characterTotalDamage":1200}""");

        When("I finish it");
        var response = await FinishQuestAsync();

        Then("I expect a new high score at rank 2, with no rank before, and the rival listed above");
        var ranking = (await response.ReadGameJsonAsync()).GetProperty("ranking");
        ranking.GetProperty("isHighScoreUpdated").GetBoolean().Should().BeTrue();
        ranking.GetProperty("rank").GetInt32().Should().Be(2);
        ranking.GetProperty("beforeRank").GetInt32().Should().Be(0);
        ranking.GetProperty("rankingScore").GetProperty("totalScore").GetInt32().Should().Be(23214);
        ranking.GetProperty("rankingScore").GetProperty("userProfile").GetProperty("userId").GetInt64().Should().Be(Defaults.UserId);
        ranking.GetProperty("aroundRankingScores").EnumerateArray()
            .Select(entry => (entry.GetProperty("rank").GetInt32(), entry.GetProperty("userProfile").GetProperty("userId").GetInt64()))
            .Should().Equal((1, RivalUserId));

        Then("I expect the run saved as the best for the event");
        var saved = Saved().Rankings.Should().ContainSingle().Subject;
        saved.MasterEventId.Should().Be(RankingEventId);
        saved.Best!.TotalScore.Should().Be(23214);
        saved.Best.ClearTime.Should().Be(4200);
    }

    [Fact(DisplayName = "Quest finish should send an empty ranking when a ranked quest is finished without a score")]
    public async Task Test53()
    {
        Given("a ranked event for the episode and no score");
        SetUpRankingEvent();

        When("I finish it");
        var response = await FinishQuestAsync();

        Then("I expect no rank and nothing recorded");
        var ranking = (await response.ReadGameJsonAsync()).GetProperty("ranking");
        ranking.GetProperty("rank").GetInt32().Should().Be(0);
        ranking.GetProperty("aroundRankingScores").GetArrayLength().Should().Be(0);
        Saved().Rankings.Should().BeEmpty();
    }

    [Theory(DisplayName = "Quest finish should send the quest's tries, using one only when the quest is won, when")]
    [InlineData("the quest is won", true, 1)]
    [InlineData("the quest is lost", false, 0)]
    public async Task Test54(string _, bool isCleared, int consumed)
    {
        Given("a quest with three tries a day");
        _masterDataProviderMock
            .Setup(a => a.FindPlayLimit(EpisodeId))
            .Returns(new EpisodePlayLimitMasterInfo(EpisodeId, 3, PlayCountReset.Daily));
        _request.IsCleared = isCleared;

        When("I finish it");
        var response = await FinishQuestAsync();

        Then("I expect the ticket with the tries used");
        var ticket = (await response.ReadGameJsonAsync()).GetProperty("tickets").EnumerateArray().Should().ContainSingle().Subject;
        ticket.GetProperty("masterQuestEpisodeId").GetInt64().Should().Be(EpisodeId);
        ticket.GetProperty("consumedTicketCount").GetInt32().Should().Be(consumed);
        Saved().EpisodeTickets.Sum(saved => saved.ConsumedCount).Should().Be(consumed);
    }

    private void SetUpRankingEvent()
    {
        _masterDataProviderMock
            .Setup(a => a.EventOfEpisode(EpisodeId))
            .Returns(new EventMasterInfo(RankingEventId, EpisodeId, EventMasterInfo.RankingType, false, ReleaseWindow.Always, ReleaseWindow.Never));
        _gameDatabaseProviderMock
            .Setup(a => a.ListRankedPlayersAsync(It.IsAny<long>()))
            .ReturnsAsync(() =>
            [
                _player!,
                new PlayerDataModel
                {
                    Number = RivalNumber,
                    Name = "Rival",
                    RegisteredAt = Defaults.RegisteredAtUnixSeconds,
                    Rankings =
                    [
                        new RankingDataModel
                        {
                            MasterEventId = RankingEventId,
                            Best = new RankingRunDataModel
                            {
                                MasterQuestEpisodeId = EpisodeId,
                                MasterQuestChapterId = ChapterId,
                                TotalScore = 30000,
                                AchievedAt = Defaults.RegisteredAtUnixSeconds,
                            },
                        },
                    ],
                },
            ]);
    }
}
