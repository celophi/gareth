using Gareth.Components.Pages;
using Gareth.Shared;

namespace Gareth.Tests.Unit.Pages;

public class TrafficTests
{
    [Fact(DisplayName = "Traffic should draw the oldest request on the left, scale to the slowest, and mark the refused one")]
    public void Test1()
    {
        Given("three requests, newest first, the middle one refused and slowest");
        var requests = Log((200, 1.0), (400, 4.0), (200, 2.0));

        When("I sum them up");
        var traffic = Traffic.Of(requests);

        Then("I expect the line from oldest to newest, with the slowest at the top");
        traffic.Line.Should().Be("0,106 500,12 1000,153");
        traffic.Area.Should().Be("M0,200 L0,106 L500,12 L1000,153 L1000,200 Z");

        Then("I expect one refused mark, and two thirds answered");
        traffic.Failures.Should().Equal(("500", "12"));
        traffic.OkPercent.Should().BeApproximately(66.67, 0.01);
    }

    [Fact(DisplayName = "Traffic should draw a single request in the middle of the chart")]
    public void Test2()
    {
        Given("one request");
        var requests = Log((200, 4.0));

        When("I sum it up");
        var traffic = Traffic.Of(requests);

        Then("I expect one point, in the middle and at the top, and nothing refused");
        traffic.Line.Should().Be("500,12");
        traffic.Failures.Should().BeEmpty();
    }

    private static IReadOnlyList<RequestLogEntry> Log(params (int StatusCode, double Milliseconds)[] newestFirst) =>
        [.. newestFirst.Select(request => new RequestLogEntry(
            new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero), "POST", "/api/request", request.StatusCode, request.Milliseconds, "1000001"))];
}
