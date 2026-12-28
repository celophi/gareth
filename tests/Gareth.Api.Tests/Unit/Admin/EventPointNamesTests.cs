using Gareth.Api.Admin;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.MasterData;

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

    [Trait(GameData.Trait, GameData.Value)]
    [Fact(DisplayName = "Event point names should give every event's points in the game's real tables a name of their own")]
    public void Test2()
    {
        Given("the event points of the game's extracted master data");
        var directory = RepositoryMasterDirectory();
        GameData.Require(Directory.Exists(directory), $"The extracted master data is not at {directory}.");
        var points = new MasterDataProvider(new MasterDataOptions { Directory = directory }, GameCalendar.Today).EventPoints;

        When("I name them");
        var names = points.Select(point => EventPointNames.Of(point.MasterPointId)).ToList();

        Then("I expect a different name for each, and none that is only its number");
        names.Should().NotBeEmpty().And.OnlyHaveUniqueItems()
            .And.OnlyContain(name => !name.StartsWith("Event points", StringComparison.Ordinal), "the dashboard would show these as a number; add their names to EventPointNames");
    }

    private static string RepositoryMasterDirectory() =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "server", "master"));
}
