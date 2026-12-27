using Gareth.Api.Admin;

namespace Gareth.Api.Tests.Unit.Admin;

public class EventPointNamesTests
{
    [Theory(DisplayName = "Event point names should give the game's name for ")]
    [InlineData("a story event's points", 401020047, "EP (Secrets of Kett Manor)")]
    [InlineData("a story event's High Level points", 401020048, "High Level EP (Secrets of Kett Manor)")]
    [InlineData("a treasure rush, with the month that tells it apart", 401020018, "EP (Coffer Chaos, June 2022)")]
    [InlineData("the ranked events' points", 401020046, "Ranking EP")]
    [InlineData("a point it does not know", 401029999, "Event points 401029999")]
    public void Test1(string _, long masterPointId, string expected)
    {
        When("I name the point");
        var name = EventPointNames.Of(masterPointId);

        Then("I expect the name");
        name.Should().Be(expected);
    }
}
