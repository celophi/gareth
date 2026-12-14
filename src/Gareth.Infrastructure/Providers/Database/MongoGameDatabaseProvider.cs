using Gareth.Infrastructure.Providers.Database.DataModels;
using MongoDB.Driver;

namespace Gareth.Infrastructure.Providers.Database;

internal sealed class MongoGameDatabaseProvider : IGameDatabaseProvider, IDisposable
{
    public const string DefaultDatabaseName = "gareth";
    public const string AccountsCollectionName = "accounts";
    public const string PlayersCollectionName = "players";
    public const string CountersCollectionName = "counters";
    public const string AccountNumberCounterId = "accountNumber";
    public const string UuidIndexName = "uuid_unique";

    private readonly MongoClient _client;
    private readonly IMongoCollection<AccountDataModel> _accounts;
    private readonly IMongoCollection<PlayerDataModel> _players;
    private readonly IMongoCollection<CounterDataModel> _counters;

    public MongoGameDatabaseProvider(string connectionString)
    {
        MongoMappings.EnsureRegistered();

        var url = MongoUrl.Create(connectionString);
        _client = new MongoClient(url);

        var database = _client.GetDatabase(url.DatabaseName ?? DefaultDatabaseName);
        _accounts = database.GetCollection<AccountDataModel>(AccountsCollectionName);
        _players = database.GetCollection<PlayerDataModel>(PlayersCollectionName);
        _counters = database.GetCollection<CounterDataModel>(CountersCollectionName);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _accounts.Indexes.CreateOneAsync(
            new CreateIndexModel<AccountDataModel>(
                Builders<AccountDataModel>.IndexKeys.Ascending(account => account.Uuid),
                new CreateIndexOptions { Unique = true, Name = UuidIndexName }),
            cancellationToken: cancellationToken);
    }

    public async Task<long> NextAccountNumberAsync()
    {
        var counter = await _counters.FindOneAndUpdateAsync(
            Builders<CounterDataModel>.Filter.Eq(counter => counter.Id, AccountNumberCounterId),
            Builders<CounterDataModel>.Update.Inc(counter => counter.Sequence, 1),
            new FindOneAndUpdateOptions<CounterDataModel>
            {
                IsUpsert = true,
                ReturnDocument = ReturnDocument.After,
            });

        return counter.Sequence;
    }

    public Task SetAccountNumberFloorAsync(long number) => _counters.UpdateOneAsync(
        Builders<CounterDataModel>.Filter.Eq(counter => counter.Id, AccountNumberCounterId),
        Builders<CounterDataModel>.Update.Max(counter => counter.Sequence, number),
        new UpdateOptions { IsUpsert = true });

    public Task InsertAccountAsync(AccountDataModel account) => _accounts.InsertOneAsync(account);

    public async Task<AccountDataModel?> GetAccountByUuidAsync(string uuid) =>
        await _accounts.Find(account => account.Uuid == uuid).FirstOrDefaultAsync();

    public async Task<AccountDataModel?> GetAccountByNumberAsync(long number) =>
        await _accounts.Find(account => account.Number == number).FirstOrDefaultAsync();

    public Task<List<AccountDataModel>> ListAccountsAsync() =>
        _accounts.Find(FilterDefinition<AccountDataModel>.Empty).SortBy(account => account.Number).ToListAsync();

    public async Task<int> CountAccountsAsync() =>
        (int)await _accounts.CountDocumentsAsync(FilterDefinition<AccountDataModel>.Empty);

    public async Task<bool> InsertPlayerIfAbsentAsync(PlayerDataModel player)
    {
        try
        {
            await _players.InsertOneAsync(player);

            return true;
        }
        catch (MongoWriteException exception) when (exception.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }

    public async Task<PlayerDataModel?> GetPlayerByNumberAsync(long number) =>
        await _players.Find(player => player.Number == number).FirstOrDefaultAsync();

    public Task UpdatePlayerAsync(PlayerDataModel player) => _players.ReplaceOneAsync(
        Builders<PlayerDataModel>.Filter.Eq(existing => existing.Number, player.Number),
        player);

    public Task<List<PlayerDataModel>> ListPlayersAsync() =>
        _players.Find(FilterDefinition<PlayerDataModel>.Empty).SortBy(player => player.Number).ToListAsync();

    public void Dispose() => _client.Dispose();
}
