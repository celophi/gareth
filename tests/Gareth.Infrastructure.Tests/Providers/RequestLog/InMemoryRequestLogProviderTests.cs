using Gareth.Infrastructure.Providers.RequestLog;

namespace Gareth.Infrastructure.Tests.Providers.RequestLog;

public class InMemoryRequestLogProviderTests
{
    private readonly InMemoryRequestLogProvider _requestLog = new(capacity: 3);

    [Fact(DisplayName = "In memory request log provider should list the newest request first")]
    public async Task Test1()
    {
        Given("two requests were logged");
        await _requestLog.AppendAsync(Entry("/first"));
        await _requestLog.AppendAsync(Entry("/second"));

        When("I list the requests");
        var entries = await _requestLog.ListNewestFirstAsync(10);

        Then("I expect the newest request first");
        entries.Select(entry => entry.Path).Should().Equal("/second", "/first");
    }

    [Fact(DisplayName = "In memory request log provider should drop the oldest request when it is full")]
    public async Task Test2()
    {
        Given("the log is full");
        await _requestLog.AppendAsync(Entry("/1"));
        await _requestLog.AppendAsync(Entry("/2"));
        await _requestLog.AppendAsync(Entry("/3"));

        When("I log one more request");
        await _requestLog.AppendAsync(Entry("/4"));

        Then("I expect the oldest request to be gone");
        (await _requestLog.ListNewestFirstAsync(10)).Select(entry => entry.Path).Should().Equal("/4", "/3", "/2");
    }

    [Fact(DisplayName = "In memory request log provider should return at most the requested number of requests")]
    public async Task Test3()
    {
        Given("three requests were logged");
        await _requestLog.AppendAsync(Entry("/1"));
        await _requestLog.AppendAsync(Entry("/2"));
        await _requestLog.AppendAsync(Entry("/3"));

        When("I list one request");
        var entries = await _requestLog.ListNewestFirstAsync(1);

        Then("I expect only the newest");
        entries.Select(entry => entry.Path).Should().Equal("/3");
    }

    private static RequestLogDataModel Entry(string path) => new()
    {
        At = Defaults.UtcNow,
        Method = "POST",
        Path = path,
        StatusCode = 200,
        Duration = TimeSpan.FromMilliseconds(1),
    };
}
