using Gareth.Components.Pages;
using Gareth.Services;
using Gareth.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Tests.Pages;

public class RequestsTests : BunitContext
{
    private static readonly IReadOnlyList<RequestLogEntry> Entries =
    [
        new(new DateTimeOffset(2026, 12, 13, 9, 30, 1, TimeSpan.Zero), "POST", "/api/title/start", 400, 3.25, "1000001", "{\"language\":0}"),
        new(new DateTimeOffset(2026, 12, 13, 9, 30, 0, TimeSpan.Zero), "GET", "/maintenance", 200, 0.5, null),
    ];

    [Fact(DisplayName = "Requests page should show a row for each request, newest first")]
    public void Test1()
    {
        Given("the api returns two requests");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Requests = () => Task.FromResult(Entries) });

        When("I show the requests page");
        var cut = Render<Requests>();

        Then("I expect a row for each request in the order the api gave");
        var rows = cut.FindAll("tbody tr");
        rows.Should().HaveCount(2);
        rows[0].TextContent.Should().Contain("09:30:01").And.Contain("/api/title/start").And.Contain("1000001");
        rows[1].TextContent.Should().Contain("/maintenance").And.Contain("none");
    }

    [Fact(DisplayName = "Requests page should say in words whether a request failed, not only in colour")]
    public void Test2()
    {
        Given("the api returns a failed and a successful request");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Requests = () => Task.FromResult(Entries) });

        When("I show the requests page");
        var cut = Render<Requests>();

        Then("I expect the status cells to say failed and ok");
        cut.FindAll("tbody tr").Select(row => row.Children[3].TextContent.Trim()).Should().Equal("400 failed", "200 ok");
    }

    [Fact(DisplayName = "Requests page should offer a refresh link")]
    public void Test3()
    {
        Given("the api returns no requests");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Requests = () => Task.FromResult<IReadOnlyList<RequestLogEntry>>([]) });

        When("I show the requests page");
        var cut = Render<Requests>();

        Then("I expect a link that reloads the page");
        cut.Find("a[href='requests']").TextContent.Should().Be("Refresh");
    }

    [Fact(DisplayName = "Requests page should alert when the api is unreachable")]
    public void Test4()
    {
        Given("the api is unreachable");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient());

        When("I show the requests page");
        var cut = Render<Requests>();

        Then("I expect an alert saying the request log could not be loaded");
        cut.Find("[role=alert]").TextContent.Should().Contain("Could not load the request log");
    }
}
