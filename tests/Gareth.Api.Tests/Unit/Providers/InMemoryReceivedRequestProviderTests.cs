using Gareth.Infrastructure.Providers.ReceivedRequests;

namespace Gareth.Api.Tests.Unit.Providers;

public class InMemoryReceivedRequestProviderTests
{
    private static readonly DateTimeOffset ForgetAt = Defaults.UtcNow.AddMinutes(5);

    private readonly InMemoryReceivedRequestProvider _receivedRequests = new();

    [Fact(DisplayName = "In memory received request provider should refuse a request it still remembers")]
    public void Test1()
    {
        Given("a request was received");
        _receivedRequests.TryAdd("first", Defaults.UtcNow, ForgetAt);

        When("I add it again at the last moment it is remembered");
        var isAdded = _receivedRequests.TryAdd("first", ForgetAt, ForgetAt);

        Then("I expect it to be refused");
        isAdded.Should().BeFalse();
    }

    [Fact(DisplayName = "In memory received request provider should accept different requests")]
    public void Test2()
    {
        Given("a request was received");
        _receivedRequests.TryAdd("first", Defaults.UtcNow, ForgetAt);

        When("I add another one");
        var isAdded = _receivedRequests.TryAdd("second", Defaults.UtcNow, ForgetAt);

        Then("I expect it to be accepted");
        isAdded.Should().BeTrue();
    }

    [Fact(DisplayName = "In memory received request provider should forget only the requests whose time has passed, so that it does not grow forever")]
    public void Test3()
    {
        Given("one request to forget sooner than the other");
        _receivedRequests.TryAdd("later", Defaults.UtcNow, ForgetAt.AddMinutes(5));
        _receivedRequests.TryAdd("sooner", Defaults.UtcNow, ForgetAt);

        When("I add a request after the first time has passed");
        _receivedRequests.TryAdd("new", ForgetAt.AddSeconds(1), ForgetAt.AddMinutes(6));

        Then("I expect the sooner one to be gone and the later one to be remembered");
        _receivedRequests.Count.Should().Be(2);
        _receivedRequests.TryAdd("later", ForgetAt.AddSeconds(1), ForgetAt.AddMinutes(6)).Should().BeFalse();
    }
}
