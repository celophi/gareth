using Gareth.Components.Pages;
using Gareth.Services;
using Gareth.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Tests.Pages;

public class HomeTests : BunitContext
{
    private static readonly ServerStatus Status = new("1.0.0", 3, "9f86d081884c7d65", "gareth", null, false);

    [Fact(DisplayName = "Status page should list the server facts as a description list")]
    public void Test1()
    {
        Given("the api returns the server status");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Status = () => Task.FromResult(Status) });

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect each fact to be a term with its value");
        var facts = cut.FindAll("dl.facts > div").Select(fact => (fact.QuerySelector("dt")!.TextContent, fact.QuerySelector("dd")!.TextContent.Trim())).ToList();
        facts.Should().Contain(("Accounts", "3"));
        facts.Should().Contain(("Maintenance", "Off"));
        facts.Should().Contain(("Server hash", "gareth"));
        facts.Should().Contain(("Signing key fingerprint (SHA-256)", "9f86d081884c7d65"));
    }

    [Fact(DisplayName = "Status page should say the built-in catalog is used when no catalog hash is set")]
    public void Test2()
    {
        Given("the api returns a status without a catalog hash");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Status = () => Task.FromResult(Status) });

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect the catalog fact to explain that clients use their built-in catalog");
        cut.Markup.Should().Contain("Not set: clients use their built-in catalog");
    }

    [Fact(DisplayName = "Status page should announce that it is loading when the api has not responded yet")]
    public void Test3()
    {
        Given("the api has not responded yet");
        var response = new TaskCompletionSource<ServerStatus>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Status = () => response.Task });

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect a status message saying it is loading");
        cut.Find("[role=status]").TextContent.Should().Contain("Loading");
    }

    [Fact(DisplayName = "Status page should alert when the api is unreachable")]
    public void Test4()
    {
        Given("the api is unreachable");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient());

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect an alert saying the status could not be loaded");
        cut.Find("[role=alert]").TextContent.Should().Contain("Could not load the server status");
    }

    [Fact(DisplayName = "Status page should say players see the maintenance notice when maintenance is on")]
    public void Test5()
    {
        Given("the api returns a status with maintenance on");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Status = () => Task.FromResult(Status with { MaintenanceEnabled = true }) });

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect the maintenance fact to say it is on and what players see");
        cut.FindAll("dl.facts > div")
            .Single(fact => fact.QuerySelector("dt")!.TextContent == "Maintenance")
            .QuerySelector("dd")!.TextContent.Should().Be("On: players see the maintenance notice");
    }

    [Fact(DisplayName = "Status page should show the catalog hash as code when one is set")]
    public void Test6()
    {
        Given("the api returns a status with a catalog hash");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Status = () => Task.FromResult(Status with { CatalogHash = "21c60e465c3740f04c610121702a7005" }),
        });

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect the catalog hash in a code element and no built-in catalog note");
        cut.FindAll("dl.facts > div")
            .Single(fact => fact.QuerySelector("dt")!.TextContent == "Asset catalog hash")
            .QuerySelector("dd code")!.TextContent.Should().Be("21c60e465c3740f04c610121702a7005");
        cut.Markup.Should().NotContain("built-in catalog");
    }

    [Theory(DisplayName = "Status page should show the release and a short commit when the version ")]
    [InlineData("has a commit", "0.1.0+242a35f6985c6bb8d73bb05ff1f817485bc638c9", "0.1.0", "242a35f")]
    [InlineData("has no commit", "0.1.0", "0.1.0", null)]
    [InlineData("has something too short to be a commit", "0.1.0+local", "0.1.0", null)]
    public void Test7(string _, string version, string expectedRelease, string? expectedCommit)
    {
        Given("the api returns a status with the version");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Status = () => Task.FromResult(Status with { Version = version }) });

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect the release, followed by the first seven characters of the commit when there is one");
        var value = cut.FindAll("dl.facts > div").Single(fact => fact.QuerySelector("dt")!.TextContent == "Version").QuerySelector("dd")!;
        value.FirstChild!.TextContent.Trim().Should().Be(expectedRelease);
        value.QuerySelector("code")?.TextContent.Should().Be(expectedCommit);
        value.QuerySelectorAll("code").Should().HaveCount(expectedCommit is null ? 0 : 1);
    }
}
