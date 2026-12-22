using MongoDB.Bson;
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
    public const string SettingsCollectionName = "settings";
    public const string CalendarSettingId = "calendar";
    public const string UuidIndexName = "uuid_unique";
    public const string DataTransfersCollectionName = "transfers";
    public const string TransferCodeIndexName = "code_unique";
    public const string TransferTokenIndexName = "token";
    public const string FriendshipsCollectionName = "friendships";
    public const string FriendshipPairIndexName = "pair_unique";
    public const string FriendshipApplicantIndexName = "applicant";
    public const string FriendshipTargetIndexName = "target";

    private readonly MongoClient _client;
    private readonly IMongoCollection<AccountDataModel> _accounts;
    private readonly IMongoCollection<PlayerDataModel> _players;
    private readonly IMongoCollection<CounterDataModel> _counters;
    private readonly IMongoCollection<CalendarDataModel> _settings;
    private readonly IMongoCollection<DataTransferDataModel> _transfers;
    private readonly IMongoCollection<FriendshipDataModel> _friendships;

    public MongoGameDatabaseProvider(string connectionString)
    {
        MongoMappings.EnsureRegistered();

        var url = MongoUrl.Create(connectionString);
        _client = new MongoClient(url);

        var database = _client.GetDatabase(url.DatabaseName ?? DefaultDatabaseName);
        _accounts = database.GetCollection<AccountDataModel>(AccountsCollectionName);
        _players = database.GetCollection<PlayerDataModel>(PlayersCollectionName);
        _counters = database.GetCollection<CounterDataModel>(CountersCollectionName);
        _settings = database.GetCollection<CalendarDataModel>(SettingsCollectionName);
        _transfers = database.GetCollection<DataTransferDataModel>(DataTransfersCollectionName);
        _friendships = database.GetCollection<FriendshipDataModel>(FriendshipsCollectionName);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _accounts.Indexes.CreateOneAsync(
            new CreateIndexModel<AccountDataModel>(
                Builders<AccountDataModel>.IndexKeys.Ascending(account => account.Uuid),
                new CreateIndexOptions { Unique = true, Name = UuidIndexName }),
            cancellationToken: cancellationToken);
        await _transfers.Indexes.CreateManyAsync(
            [
                new CreateIndexModel<DataTransferDataModel>(
                    Builders<DataTransferDataModel>.IndexKeys.Ascending(transfer => transfer.Code),
                    new CreateIndexOptions { Unique = true, Name = TransferCodeIndexName }),
                new CreateIndexModel<DataTransferDataModel>(
                    Builders<DataTransferDataModel>.IndexKeys.Ascending(transfer => transfer.Token),
                    new CreateIndexOptions { Name = TransferTokenIndexName }),
            ],
            cancellationToken);
        await _friendships.Indexes.CreateManyAsync(
            [
                new CreateIndexModel<FriendshipDataModel>(
                    Builders<FriendshipDataModel>.IndexKeys.Ascending(friendship => friendship.Pair),
                    new CreateIndexOptions { Unique = true, Name = FriendshipPairIndexName }),
                new CreateIndexModel<FriendshipDataModel>(
                    Builders<FriendshipDataModel>.IndexKeys.Ascending(friendship => friendship.Applicant),
                    new CreateIndexOptions { Name = FriendshipApplicantIndexName }),
                new CreateIndexModel<FriendshipDataModel>(
                    Builders<FriendshipDataModel>.IndexKeys.Ascending(friendship => friendship.Target),
                    new CreateIndexOptions { Name = FriendshipTargetIndexName }),
            ],
            cancellationToken);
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

    public async Task MoveAccountAsync(long from, AccountDataModel account)
    {
        await _accounts.DeleteOneAsync(existing => existing.Number == from);
        await _accounts.InsertOneAsync(account);
    }

    public Task ReplaceAccountAsync(AccountDataModel account) => _accounts.ReplaceOneAsync(
        existing => existing.Number == account.Number,
        account,
        new ReplaceOptions { IsUpsert = true });

    public async Task<DataTransferDataModel?> GetDataTransferByNumberAsync(long number) =>
        await _transfers.Find(transfer => transfer.Number == number).FirstOrDefaultAsync();

    public async Task<DataTransferDataModel?> GetDataTransferByCodeAsync(string code) =>
        await _transfers.Find(transfer => transfer.Code == code).FirstOrDefaultAsync();

    public async Task<DataTransferDataModel?> GetDataTransferByTokenAsync(string token) =>
        await _transfers.Find(transfer => transfer.Token == token).FirstOrDefaultAsync();

    public Task SaveDataTransferAsync(DataTransferDataModel transfer) => _transfers.ReplaceOneAsync(
        existing => existing.Number == transfer.Number,
        transfer,
        new ReplaceOptions { IsUpsert = true });

    public Task DeleteDataTransferAsync(long number) => _transfers.DeleteOneAsync(transfer => transfer.Number == number);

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

    public async Task<PlayerSave> UpdatePlayerAsync(PlayerDataModel player)
    {
        var filter = Builders<PlayerDataModel>.Filter;
        var sameVersion = player.Version == 0
            ? filter.Or(filter.Eq(existing => existing.Version, 0), filter.Exists(existing => existing.Version, false))
            : filter.Eq(existing => existing.Version, player.Version);
        var fields = (player with { Version = player.Version + 1 }).ToBsonDocument();
        fields.Remove("_id");
        var result = await _players.UpdateOneAsync(
            filter.And(filter.Eq(existing => existing.Number, player.Number), sameVersion),
            new BsonDocument("$set", fields));

        return result.MatchedCount == 1 ? PlayerSave.Saved : PlayerSave.Conflict;
    }

    public Task<List<PlayerDataModel>> ListPlayerNamesAsync() =>
        _players.Find(FilterDefinition<PlayerDataModel>.Empty)
            .Project<PlayerDataModel>(Builders<PlayerDataModel>.Projection.Include(player => player.Name))
            .SortBy(player => player.Number)
            .ToListAsync();

    public Task<List<PlayerDataModel>> ListRankedPlayersAsync(long masterEventId)
    {
        var ranked = Builders<RankingDataModel>.Filter.And(
            Builders<RankingDataModel>.Filter.Eq(ranking => ranking.MasterEventId, masterEventId),
            Builders<RankingDataModel>.Filter.Ne(ranking => ranking.Best, null));

        return _players
            .Find(Builders<PlayerDataModel>.Filter.ElemMatch(player => player.Rankings, ranked))
            .Project<PlayerDataModel>(Builders<PlayerDataModel>.Projection
                .Include(player => player.Name)
                .Include(player => player.FavoriteMasterCharacterId)
                .Include(player => player.RankExp)
                .Include(player => player.RankLevel)
                .Include(player => player.RegisteredAt)
                .ElemMatch(player => player.Rankings, ranked))
            .SortBy(player => player.Number)
            .ToListAsync();
    }

    public Task<List<PlayerDataModel>> ListPlayerCardsAsync(IReadOnlyCollection<long>? numbers) =>
        _players
            .Find(numbers is null ? FilterDefinition<PlayerDataModel>.Empty : Builders<PlayerDataModel>.Filter.In(player => player.Number, numbers))
            .Project<PlayerDataModel>(Builders<PlayerDataModel>.Projection
                .Include(player => player.Name)
                .Include(player => player.FavoriteMasterCharacterId)
                .Include(player => player.RankExp)
                .Include(player => player.RankLevel)
                .Include(player => player.RegisteredAt)
                .Include(player => player.MissionsSeenAt)
                .Include(player => player.Parties)
                .Include(player => player.SelectedPartyId))
            .SortBy(player => player.Number)
            .ToListAsync();

    public Task<List<FriendshipDataModel>> ListFriendshipsAsync(long number) =>
        _friendships
            .Find(Builders<FriendshipDataModel>.Filter.Or(
                Builders<FriendshipDataModel>.Filter.Eq(friendship => friendship.Applicant, number),
                Builders<FriendshipDataModel>.Filter.Eq(friendship => friendship.Target, number)))
            .SortBy(friendship => friendship.AppliedAt)
            .ToListAsync();

    public async Task<bool> InsertFriendshipAsync(FriendshipDataModel friendship)
    {
        try
        {
            await _friendships.InsertOneAsync(friendship);

            return true;
        }
        catch (MongoWriteException exception) when (exception.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }

    public async Task<bool> ApproveFriendshipAsync(string id, long approvedAt) =>
        (await _friendships.UpdateOneAsync(
            Builders<FriendshipDataModel>.Filter.And(
                Builders<FriendshipDataModel>.Filter.Eq(friendship => friendship.Id, id),
                Builders<FriendshipDataModel>.Filter.Eq(friendship => friendship.ApprovedAt, null)),
            Builders<FriendshipDataModel>.Update.Set(friendship => friendship.ApprovedAt, approvedAt))).ModifiedCount == 1;

    public async Task<bool> DeleteFriendshipAsync(string id) =>
        (await _friendships.DeleteOneAsync(friendship => friendship.Id == id)).DeletedCount == 1;

    public async Task<CalendarDataModel?> GetCalendarAsync() =>
        await _settings.Find(calendar => calendar.Id == CalendarSettingId).FirstOrDefaultAsync();

    public Task SaveCalendarAsync(CalendarDataModel calendar) => _settings.ReplaceOneAsync(
        stored => stored.Id == CalendarSettingId,
        calendar with { Id = CalendarSettingId },
        new ReplaceOptions { IsUpsert = true });

    public void Dispose() => _client.Dispose();
}
