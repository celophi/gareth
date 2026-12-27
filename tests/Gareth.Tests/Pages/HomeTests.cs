using Gareth.Components.Pages;
using Gareth.Services;
using Gareth.Shared;
using Gareth.Tests.Screens;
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
        var screen = this.Show<Home>();

        Then("I expect each fact to be a term with its value");
        screen.Facts.Should().Contain(("Accounts", "3"));
        screen.Facts.Should().Contain(("Maintenance", "Off"));
        screen.Facts.Should().Contain(("Server hash", "gareth"));
        screen.Facts.Should().Contain(("Signing key fingerprint (SHA-256)", "9f86d081884c7d65"));
    }

    [Fact(DisplayName = "Status page should say the built-in catalog is used when no catalog hash is set")]
    public void Test2()
    {
        Given("the api returns a status without a catalog hash");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Status = () => Task.FromResult(Status) });

        When("I show the status page");
        var screen = this.Show<Home>();

        Then("I expect the catalog fact to explain that clients use their built-in catalog");
        screen.Facts.Should().Contain(("Asset catalog hash", "Not set: clients use their built-in catalog"));
    }

    [Fact(DisplayName = "Status page should announce that it is loading when the api has not responded yet")]
    public void Test3()
    {
        Given("the api has not responded yet");
        var response = new TaskCompletionSource<ServerStatus>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Status = () => response.Task });

        When("I show the status page");
        var screen = this.Show<Home>();

        Then("I expect a status message saying it is loading");
        screen.Status.Should().Contain("Loading");
    }

    [Fact(DisplayName = "Status page should alert when the api is unreachable")]
    public void Test4()
    {
        Given("the api is unreachable");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient());

        When("I show the status page");
        var screen = this.Show<Home>();

        Then("I expect an alert saying the status could not be loaded");
        screen.Alert.Should().Contain("Could not load the server status");
    }

    [Fact(DisplayName = "Status page should say players see the maintenance notice when maintenance is on")]
    public void Test5()
    {
        Given("the api returns a status with maintenance on");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Status = () => Task.FromResult(Status with { MaintenanceEnabled = true }) });

        When("I show the status page");
        var screen = this.Show<Home>();

        Then("I expect the maintenance fact to say it is on and what players see");
        screen.Facts.Should().Contain(("Maintenance", "On: players see the maintenance notice"));
    }

    [Fact(DisplayName = "Status page should show the catalog hash when one is set")]
    public void Test6()
    {
        Given("the api returns a status with a catalog hash");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Status = () => Task.FromResult(Status with { CatalogHash = "21c60e465c3740f04c610121702a7005" }),
        });

        When("I show the status page");
        var screen = this.Show<Home>();

        Then("I expect the catalog hash instead of the built-in catalog note");
        screen.Facts.Should().Contain(("Asset catalog hash", "21c60e465c3740f04c610121702a7005"));
    }

    [Theory(DisplayName = "Status page should show the release and a short commit when the version ")]
    [InlineData("has a commit", "0.1.0+242a35f6985c6bb8d73bb05ff1f817485bc638c9", "0.1.0 242a35f")]
    [InlineData("has no commit", "0.1.0", "0.1.0")]
    [InlineData("has something too short to be a commit", "0.1.0+local", "0.1.0")]
    public void Test7(string _, string version, string expected)
    {
        Given("the api returns a status with the version");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Status = () => Task.FromResult(Status with { Version = version }) });

        When("I show the status page");
        var screen = this.Show<Home>();

        Then("I expect the release, followed by the first seven characters of the commit when there is one");
        screen.Facts.Should().Contain(("Version", expected));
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
        var screen = this.Show<Home>();

        Then("I expect the tile to link to the game date page with the date it shows");
        screen.Facts.Should().Contain(("Game date", expected));
        screen.Link(expected).Address.Should().Be("calendar");
    }

    [Fact(DisplayName = "Status page should say the game date is unknown when the api cannot give it")]
    public void Test9()
    {
        Given("the api returns the status but not the game date");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Status = () => Task.FromResult(Status) });

        When("I show the status page");
        var screen = this.Show<Home>();

        Then("I expect the game date tile to say unknown and the page to still show the status");
        screen.Facts.Should().Contain(("Game date", "Unknown"));
        screen.Alert.Should().BeNull();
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
        var screen = this.Show<Home>();

        Then("I expect the count, the refused count, the median and the slowest time, and a chart that says what it shows");
        var traffic = screen.Section("Traffic");
        traffic.Facts.Should().Equal(("Requests", "3"), ("Refused", "1"), ("Median", "2.0 ms"), ("Slowest", "3.0 ms"));
        traffic.Pictures.Should().Equal("Response times of the last 3 requests, oldest on the left. The slowest took 3.0 ms.");
    }

    [Theory(DisplayName = "Status page should explain the empty traffic panel when the request log ")]
    [InlineData("cannot be loaded", false, "The request log could not be loaded.")]
    [InlineData("is empty", true, "No requests yet.")]
    public void Test11(string _, bool loads, string expected)
    {
        Given("the api returns the status, but no requests");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Status = () => Task.FromResult(Status),
            Requests = loads ? () => Task.FromResult(Log()) : () => throw new HttpRequestException("Unreachable"),
        });

        When("I show the status page");
        var screen = this.Show<Home>();

        Then("I expect the traffic panel to say why it is empty, and no recent requests panel");
        screen.Section("Traffic").Text.Should().Contain(expected);
        screen.Pictures.Should().BeEmpty();
        screen.Headings.Should().Equal("Server status", "Traffic", "Server identity");
    }

    [Fact(DisplayName = "Status page should list the last eight requests, oldest first, with their status")]
    public void Test12()
    {
        Given("the api returns ten requests, the newest refused");
        var log = Log([.. Enumerable.Range(1, 10).Select(index => (index == 1 ? 400 : 200, 1.0))]);
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Status = () => Task.FromResult(Status),
            Requests = () => Task.FromResult(log),
        });

        When("I show the status page");
        var screen = this.Show<Home>();

        Then("I expect the eight newest, oldest first, with the newest shown as a 400");
        screen.Section("Recent requests").ListItems.Should().Equal(
            [.. Enumerable.Range(1, 8).Reverse().Select(index => $"12:00:{10 - index:00}[{(index == 1 ? 400 : 200)}]POST /api/request{index}")]);
    }

    private static IReadOnlyList<RequestLogEntry> Log(params (int StatusCode, double Milliseconds)[] newestFirst) =>
        [.. newestFirst.Select((request, index) => new RequestLogEntry(
            new DateTimeOffset(2026, 12, 21, 12, 0, 10 - index - 1, TimeSpan.Zero), "POST", $"/api/request{index + 1}", request.StatusCode, request.Milliseconds, "1000001"))];
}
