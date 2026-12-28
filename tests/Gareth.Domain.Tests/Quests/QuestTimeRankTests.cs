using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Tests.Quests;

public class QuestTimeRankTests
{
    [Theory(DisplayName = "Quest time rank should give ")]
    [InlineData("S at the S time", 40, QuestTimeRankMasterInfo.RankS)]
    [InlineData("A one second past the S time", 41, QuestTimeRankMasterInfo.RankA)]
    [InlineData("A at the A time", 60, QuestTimeRankMasterInfo.RankA)]
    [InlineData("B one second past the A time", 61, QuestTimeRankMasterInfo.RankB)]
    [InlineData("B at the B time", 80, QuestTimeRankMasterInfo.RankB)]
    [InlineData("C past the B time", 81, QuestTimeRankMasterInfo.RankC)]
    public void Test1(string _, int clearTime, int expected)
    {
        Given("the story time rank: S by 40 seconds, A by 60 and B by 80");
        var timeRank = new QuestTimeRankMasterInfo(280002000001, 40, 60, 80);

        When("I rank a clear time");
        var rank = timeRank.RankOf(clearTime);

        Then("I expect its rank");
        rank.Should().Be(expected);
    }
}
