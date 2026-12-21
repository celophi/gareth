using System.Net;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Providers;

public sealed class WebProviderTests
{
    [Fact(DisplayName = "Web provider should keep trying until the server answers")]
    public async Task Test1()
    {
        Given("a server that refuses, then fails, then answers");
        using var client = new HttpClient(new StubHttpMessageHandler(null, HttpStatusCode.InternalServerError, HttpStatusCode.OK));

        When("I wait for an answer");
        var answered = await new WebProvider(client).AnswersWithinAsync("http://server.test/", TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        Then("I expect one");
        answered.Should().BeTrue();
    }

    [Fact(DisplayName = "Web provider should give up when the server does not answer in time")]
    public async Task Test2()
    {
        Given("a server that never answers");
        using var client = new HttpClient(new StubHttpMessageHandler());

        When("I wait a moment for an answer");
        var answered = await new WebProvider(client).AnswersWithinAsync("http://server.test/", TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);

        Then("I expect none");
        answered.Should().BeFalse();
    }

    [Fact(DisplayName = "Web provider should send the method, headers and JSON, and give back the status and body")]
    public async Task Test3()
    {
        Given("a server that answers 200 with a body");
        using var handler = new StubHttpMessageHandler(HttpStatusCode.OK) { ResponseBody = "{\"weeksBack\":0}" };
        using var client = new HttpClient(handler);

        When("I put JSON with a header");
        var reply = await new WebProvider(client).SendAsync(
            HttpMethod.Put,
            "http://server.test/admin/calendar",
            new Dictionary<string, string> { ["X-Admin-Key"] = "key" },
            "{\"gameDate\":\"today\"}",
            TestContext.Current.CancellationToken);

        Then("I expect the request as given, and the reply");
        var (request, body) = handler.Received.Should().ContainSingle().Subject;
        request.Method.Should().Be(HttpMethod.Put);
        request.RequestUri.Should().Be(new Uri("http://server.test/admin/calendar"));
        request.Headers.GetValues("X-Admin-Key").Should().Equal("key");
        body.Should().Be("{\"gameDate\":\"today\"}");
        reply.Should().Be(new WebReply(200, "{\"weeksBack\":0}"));
        reply.Succeeded.Should().BeTrue();
    }

    [Fact(DisplayName = "Web provider should send no body when there is no JSON, and say a failure is not a success")]
    public async Task Test4()
    {
        Given("a server that answers 500");
        using var handler = new StubHttpMessageHandler(HttpStatusCode.InternalServerError);
        using var client = new HttpClient(handler);

        When("I get");
        var reply = await new WebProvider(client).SendAsync(
            HttpMethod.Get, "http://server.test/admin/calendar", new Dictionary<string, string>(), null, TestContext.Current.CancellationToken);

        Then("I expect no body sent, and a reply that did not succeed");
        handler.Received.Should().ContainSingle().Which.Body.Should().BeNull();
        reply.StatusCode.Should().Be(500);
        reply.Succeeded.Should().BeFalse();
    }

    [Fact(DisplayName = "Web provider should give status 0 and the reason when the server cannot be reached")]
    public async Task Test5()
    {
        Given("a server that refuses the connection");
        using var client = new HttpClient(new StubHttpMessageHandler([null]));

        When("I get");
        var reply = await new WebProvider(client).SendAsync(
            HttpMethod.Get, "http://server.test/admin/calendar", new Dictionary<string, string>(), null, TestContext.Current.CancellationToken);

        Then("I expect status 0 and the reason");
        reply.Should().Be(new WebReply(0, "refused"));
    }
}
