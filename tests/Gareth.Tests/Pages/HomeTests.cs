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

    [Theory(DisplayName = "Status page should link the game date tile to the game date page when the game shows ")]
    [InlineData("today", 0, "Today")]
    [InlineData("an earlier date", 239, "2022-05-23")]
    public void Test8(string _, int weeksBack, string expected)
    {
        Given("the api returns the status and the game date");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Status = () => Task.FromResult(Status),
            Calendar = () => Task.FromResult(new GameCalendarStatus(weeksBack, new DateOnly(2022, 5, 23), [])),
        });

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect the tile to link to the game date page with the date it shows");
        var link = GameDateTile(cut).QuerySelector("a")!;
        link.TextContent.Should().Be(expected);
        link.GetAttribute("href").Should().Be("calendar");
    }

    [Fact(DisplayName = "Status page should say the game date is unknown when the api cannot give it")]
    public void Test9()
    {
        Given("the api returns the status but not the game date");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Status = () => Task.FromResult(Status) });

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect the game date tile to say unknown and the page to still show the status");
        GameDateTile(cut).TextContent.Trim().Should().Be("Unknown");
        cut.FindAll("[role=alert]").Should().BeEmpty();
    }

    [Fact(DisplayName = "Status page should sum up the traffic of the recent requests")]
    public void Test10()
    {
        Given("the api returns three requests, one of them refused");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Status = () => Task.FromResult(Status),
            Requests = () => Task.FromResult(Log((200, 1.0), (400, 3.0), (200, 2.0))),
        });

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect the count, the refused count, the median and the slowest time, and one refused mark on the chart");
        var stats = cut.FindAll("dl.stats > div").Select(stat => (stat.QuerySelector("dt")!.TextContent, stat.QuerySelector("dd")!.TextContent)).ToList();
        stats.Should().Equal(("Requests", "3"), ("Refused", "1"), ("Median", "2.0 ms"), ("Slowest", "3.0 ms"));
        cut.Find(".chart svg").GetAttribute("aria-label").Should().Be("Response times of the last 3 requests, oldest on the left. The slowest took 3.0 ms.");
        cut.FindAll(".chart line.fail").Should().ContainSingle();
    }

    [Fact(DisplayName = "Status page should draw a single request in the middle of the chart")]
    public void Test11()
    {
        Given("the api returns one request");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Status = () => Task.FromResult(Status),
            Requests = () => Task.FromResult(Log((200, 4.0))),
        });

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect one point, in the middle and at the top");
        cut.Find(".chart polyline").GetAttribute("points").Should().Be("500,12");
        cut.FindAll(".chart line.fail").Should().BeEmpty();
    }

    [Theory(DisplayName = "Status page should explain the empty traffic panel when the request log ")]
    [InlineData("cannot be loaded", false, "The request log could not be loaded.")]
    [InlineData("is empty", true, "No requests yet.")]
    public void Test12(string _, bool loads, string expected)
    {
        Given("the api returns the status, but no requests");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Status = () => Task.FromResult(Status),
            Requests = loads ? () => Task.FromResult(Log()) : () => throw new HttpRequestException("Unreachable"),
        });

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect the traffic panel to say why it is empty, and no recent requests panel");
        cut.Find(".traffic").TextContent.Should().Contain(expected);
        cut.FindAll(".chart").Should().BeEmpty();
        cut.FindAll(".console").Should().BeEmpty();
    }

    [Fact(DisplayName = "Status page should list the last eight requests, oldest first, with their status")]
    public void Test13()
    {
        Given("the api returns ten requests, the newest refused");
        var log = Log([.. Enumerable.Range(1, 10).Select(index => (index == 1 ? 400 : 200, 1.0))]);
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Status = () => Task.FromResult(Status),
            Requests = () => Task.FromResult(log),
        });

        When("I show the status page");
        var cut = Render<Home>();

        Then("I expect the eight newest, oldest first, with the newest marked refused");
        var lines = cut.FindAll(".console li");
        lines.Select(line => line.TextContent).Should().Equal(
            [.. Enumerable.Range(1, 8).Reverse().Select(index => $"12:00:{10 - index:00}[{(index == 1 ? 400 : 200)}]POST /api/request{index}")]);
        lines[^1].QuerySelector(".console-tag")!.ClassList.Should().Contain("console-failed");
        lines[0].QuerySelector(".console-tag")!.ClassList.Should().Contain("console-ok");
    }

    private static IReadOnlyList<RequestLogEntry> Log(params (int StatusCode, double Milliseconds)[] newestFirst) =>
        [.. newestFirst.Select((request, index) => new RequestLogEntry(
            new DateTimeOffset(2026, 12, 21, 12, 0, 10 - index - 1, TimeSpan.Zero), "POST", $"/api/request{index + 1}", request.StatusCode, request.Milliseconds, "1000001"))];

    private static AngleSharp.Dom.IElement GameDateTile(IRenderedComponent<Home> cut) =>
        cut.FindAll("dl.facts > div").Single(fact => fact.QuerySelector("dt")!.TextContent == "Game date").QuerySelector("dd")!;
}
