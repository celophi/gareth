using Gareth.Infrastructure.Settings;
using Microsoft.Extensions.Hosting;

namespace Gareth.Infrastructure.Tests.Settings;

public sealed class ContentPathsTests
{
    [Fact(DisplayName = "Content paths should resolve a relative path from the app's content root")]
    public void Test1()
    {
        Given("an app whose content root is /srv/gareth/api");
        var environment = EnvironmentAt("/srv/gareth/api");

        When("I resolve a relative path that goes up two folders");
        var resolved = ContentPaths.Resolve(environment, "../../data/server/master");

        Then("I expect the full path under /srv");
        resolved.Should().Be(Path.GetFullPath("/srv/data/server/master"));
    }

    [Fact(DisplayName = "Content paths should keep a rooted path as it is")]
    public void Test2()
    {
        Given("an app whose content root is /srv/gareth/api");
        var environment = EnvironmentAt("/srv/gareth/api");

        When("I resolve a rooted path");
        var resolved = ContentPaths.Resolve(environment, "/data/master");

        Then("I expect the same path back");
        resolved.Should().Be("/data/master");
    }

    private static IHostEnvironment EnvironmentAt(string contentRoot)
    {
        var environment = new Mock<IHostEnvironment>();
        environment.Setup(e => e.ContentRootPath).Returns(contentRoot);
        return environment.Object;
    }
}
