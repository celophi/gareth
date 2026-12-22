using Gareth.Domain.Providers;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace Gareth.Infrastructure.Providers.ReceivedRequests;

internal sealed class MongoReceivedRequestProvider : IReceivedRequestProvider, IDisposable
{
    public const string CollectionName = "receivedRequests";
    public const string ForgetAtIndexName = "forgetAt_ttl";

    private readonly MongoClient _client;
    private readonly IMongoCollection<ReceivedRequestDataModel> _received;

    static MongoReceivedRequestProvider() =>
        BsonClassMap.TryRegisterClassMap<ReceivedRequestDataModel>(map =>
        {
            map.AutoMap();
            map.MapIdMember(received => received.ContentHash);
            map.MapMember(received => received.ForgetAt).SetElementName("forgetAt");
        });

    public MongoReceivedRequestProvider(string connectionString)
    {
        var url = MongoUrl.Create(connectionString);
        _client = new MongoClient(url);
        _received = _client.GetDatabase(url.DatabaseName ?? Database.MongoGameDatabaseProvider.DefaultDatabaseName)
            .GetCollection<ReceivedRequestDataModel>(CollectionName);
    }

    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        _received.Indexes.CreateOneAsync(
            new CreateIndexModel<ReceivedRequestDataModel>(
                Builders<ReceivedRequestDataModel>.IndexKeys.Ascending(received => received.ForgetAt),
                new CreateIndexOptions { Name = ForgetAtIndexName, ExpireAfter = TimeSpan.Zero }),
            cancellationToken: cancellationToken);

    public async Task<bool> TryAddAsync(string contentHash, DateTimeOffset forgetAt)
    {
        try
        {
            await _received.InsertOneAsync(new ReceivedRequestDataModel { ContentHash = contentHash, ForgetAt = forgetAt.UtcDateTime });
            return true;
        }
        catch (MongoWriteException exception) when (exception.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }

    public void Dispose() => _client.Dispose();
}
