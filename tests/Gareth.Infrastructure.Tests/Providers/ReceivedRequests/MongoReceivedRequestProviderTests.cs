using Gareth.Infrastructure.Providers.ReceivedRequests;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Gareth.Infrastructure.Tests.Providers.ReceivedRequests;

public sealed class MongoReceivedRequestProviderTests : IClassFixture<MongoDbContainerFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset ForgetAt = Defaults.UtcNow.AddMinutes(5);

    private readonly string _connectionString;
    private readonly MongoReceivedRequestProvider _receivedRequests;

    public MongoReceivedRequestProviderTests(MongoDbContainerFixture mongoDb)
    {
        _connectionString = mongoDb.ConnectionStringFor($"gareth-tests-{Guid.NewGuid():N}");
        _receivedRequests = new MongoReceivedRequestProvider(_connectionString);
    }

    public ValueTask InitializeAsync() => new(_receivedRequests.InitializeAsync(TestContext.Current.CancellationToken));

    public async ValueTask DisposeAsync()
    {
        using var client = new MongoClient(_connectionString);
        await client.DropDatabaseAsync(MongoUrl.Create(_connectionString).DatabaseName);
        _receivedRequests.Dispose();
    }

    [Fact(DisplayName = "Mongo received requests should take a request the first time and refuse it the second")]
    public async Task Test1()
    {
        Given("a request added once");
        var first = await _receivedRequests.TryAddAsync("hash-1", ForgetAt);

        When("I add the same request again");
        var second = await _receivedRequests.TryAddAsync("hash-1", ForgetAt);

        Then("I expect only the first to be taken");
        first.Should().BeTrue();
        second.Should().BeFalse();
    }

    [Fact(DisplayName = "Mongo received requests should still refuse a request after the server restarts")]
    public async Task Test2()
    {
        Given("a request taken before a restart");
        await _receivedRequests.TryAddAsync("hash-1", ForgetAt);

        When("a new server adds it again");
        using var restarted = new MongoReceivedRequestProvider(_connectionString);
        var again = await restarted.TryAddAsync("hash-1", ForgetAt);

        Then("I expect it refused");
        again.Should().BeFalse();
    }

    [Fact(DisplayName = "Mongo received requests should take different requests")]
    public async Task Test3()
    {
        Given("a request added");
        var first = await _receivedRequests.TryAddAsync("hash-1", ForgetAt);

        When("I add a different request");
        var second = await _receivedRequests.TryAddAsync("hash-2", ForgetAt);

        Then("I expect both taken");
        first.Should().BeTrue();
        second.Should().BeTrue();
    }

    [Fact(DisplayName = "Mongo received requests should let the database forget a request at its time, with a TTL index")]
    public async Task Test4()
    {
        When("I look at the collection's indexes");
        using var client = new MongoClient(_connectionString);
        var indexes = await (await client.GetDatabase(MongoUrl.Create(_connectionString).DatabaseName)
            .GetCollection<BsonDocument>(MongoReceivedRequestProvider.CollectionName).Indexes.ListAsync(TestContext.Current.CancellationToken))
            .ToListAsync(TestContext.Current.CancellationToken);

        Then("I expect a TTL index on forgetAt that expires at the time itself");
        var ttl = indexes.Single(index => index["name"] == MongoReceivedRequestProvider.ForgetAtIndexName);
        ttl["key"].AsBsonDocument.Should().BeEquivalentTo(new BsonDocument("forgetAt", 1));
        ttl["expireAfterSeconds"].ToInt32().Should().Be(0);
    }
}
