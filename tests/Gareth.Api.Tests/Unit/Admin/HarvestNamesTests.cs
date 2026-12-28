using Gareth.Api.Admin;

namespace Gareth.Api.Tests.Unit.Admin;

public class HarvestNamesTests
{
    [Theory(DisplayName = "Harvest names should name ")]
    [InlineData("the release celebration", "release.lottery_202204_release_start", "Release Celebration Harvest")]
    [InlineData("a harvest by its kind and month", "release.lottery_202205_limited_start", "Limited Harvest (May 2022)")]
    [InlineData("a harvest whose kind has two words", "release.lottery_202212_new_year", "New Year Harvest (December 2022)")]
    [InlineData("a label with an impossible month by the points it earns", "release.lottery_202213_limited_start", "Harvest trader points 402010001")]
    [InlineData("a label of another kind by the points it earns", "release.event_scenario_1", "Harvest trader points 402010001")]
    public void Test1(string _, string releaseLabel, string expected)
    {
        When("I name the harvest");
        var name = HarvestNames.Of(releaseLabel, 402010001);

        Then("I expect the name");
        name.Should().Be(expected);
    }

    [Theory(DisplayName = "Harvest names should name a shop's harvest ")]
    [InlineData("without the month before its name", "Apr 2022 Release Celebration Harvest", "Release Celebration Harvest")]
    [InlineData("as it is when no month comes first", "Standard Harvest", "Standard Harvest")]
    [InlineData("by its id when the game's names are missing", null, "Harvest 6001002001")]
    public void Test2(string _, string? shopName, string expected)
    {
        When("I name the harvest");
        var name = HarvestNames.OfShop(shopName, 6001002001);

        Then("I expect the name");
        name.Should().Be(expected);
    }
}
