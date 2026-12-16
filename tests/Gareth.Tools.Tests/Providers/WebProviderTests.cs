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
}
