using System.Diagnostics;
using Gareth.Components.Pages;
using Gareth.Tests.Screens;
using Microsoft.AspNetCore.Http;

namespace Gareth.Tests.Pages;

public class ErrorTests : BunitContext
{
    [Fact(DisplayName = "Error page should say an error occurred, under a level one heading")]
    public void Test1()
    {
        Given("no request is in progress");
        Activity.Current = null;

        When("I show the error page");
        var screen = this.Show<Error>();

        Then("I expect a heading and a plain explanation");
        screen.Headings.Should().Equal("Error");
        screen.Text.Should().Contain("An error occurred while processing your request.");
    }

    [Fact(DisplayName = "Error page should not show a request id when it has none")]
    public void Test2()
    {
        Given("no request is in progress and there is no http context");
        Activity.Current = null;

        When("I show the error page");
        var screen = this.Show<Error>();

        Then("I expect no request id");
        screen.Text.Should().NotContain("Request ID");
    }

    [Fact(DisplayName = "Error page should show the request's trace identifier when there is no current activity")]
    public void Test3()
    {
        Given("a request with a trace identifier and no current activity");
        Activity.Current = null;
        var httpContext = new DefaultHttpContext { TraceIdentifier = "0HN8TRACE:00000001" };

        When("I show the error page for that request");
        var screen = this.Show<Error>(parameters => parameters.AddCascadingValue<HttpContext>(httpContext));

        Then("I expect the trace identifier as the request id");
        screen.Text.Should().Contain("Request ID: 0HN8TRACE:00000001");
    }

    [Fact(DisplayName = "Error page should prefer the current activity's id to the trace identifier")]
    public void Test4()
    {
        Given("a request with a trace identifier inside a running activity");
        using var activity = new Activity("dashboard-request").Start();
        var httpContext = new DefaultHttpContext { TraceIdentifier = "0HN8TRACE:00000001" };

        When("I show the error page for that request");
        var screen = this.Show<Error>(parameters => parameters.AddCascadingValue<HttpContext>(httpContext));

        Then("I expect the activity id as the request id");
        screen.Text.Should().Contain($"Request ID: {activity.Id}");
    }
}
