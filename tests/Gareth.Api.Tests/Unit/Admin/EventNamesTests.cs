using Gareth.Api.Admin;

namespace Gareth.Api.Tests.Unit.Admin;

public class EventNamesTests
{
    [Theory(DisplayName = "Event names should name ")]
    [InlineData("a story event by its number", "release.event_scenario_10", "Story event 10")]
    [InlineData("a boss rush by its number", "release.event_boss_rush_2", "Boss rush 2")]
    [InlineData("a ranked event by its month", "release.event_ranking_202205_1", "Ranked event, May 2022")]
    [InlineData("a treasure rush by its month", "release.event_treasure_rush_202206", "Treasure rush, June 2022")]
    [InlineData("a co-op treasure rush", "release.event_treasure_rush_202205_multi1", "Treasure rush, May 2022 (co-op)")]
    [InlineData("a challenge by its month", "release.event_challenge_202207", "Challenge, July 2022")]
    [InlineData("co-op quests by their month", "release.event_stagnation_202303", "Co-op quests, March 2023")]
    [InlineData("a gift quest by its month", "release.event_present_202204", "Gift quest, April 2022")]
    [InlineData("a campaign gift quest by its month and part", "release.campaign_202208_release_100days_present_3", "Campaign gift quest, August 2022 (part 3)")]
    [InlineData("a known kind without a month", "release.event_challenge_summer", "Challenge")]
    [InlineData("a label of a kind it does not know by the label", "release.event_unknown_1", "event_unknown_1")]
    [InlineData("a label without the release prefix", "event_scenario_3", "Story event 3")]
    public void Test1(string _, string releaseLabel, string expected)
    {
        When("I name the event");
        var name = EventNames.Of(releaseLabel);

        Then("I expect the name");
        name.Should().Be(expected);
    }
}
