using MongoDB.Bson;
using MongoDB.Bson.Serialization;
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
    public const string CoopRoomsCollectionName = "coopRooms";
    public const string CoopRoomNumberIndexName = "number_unique";
    public const string CoopRoomListIndexName = "chapter_status_checkedIn";
    public const string CoopRoomHostIndexName = "host";
    public const string NoticesCollectionName = "notices";
    public const string NoticeStartIndexName = "startsAtUtc";
    public const string NoticeImagesCollectionName = "noticeImages";
    public const string NoticeImageNoticeIndexName = "noticeId";

    private const int OpenCoopRoomStatus = 1;
    private const int ClosedCoopRoomStatus = 3;

    private const string RankOrderField = "rankOrder";
    private const string LastSeenField = "lastSeen";
    private const string AccountsField = "accounts";

    private static readonly string[] CardMembers =
    [
        nameof(PlayerDataModel.Name),
        nameof(PlayerDataModel.FavoriteMasterCharacterId),
        nameof(PlayerDataModel.RankExp),
        nameof(PlayerDataModel.RankLevel),
        nameof(PlayerDataModel.RegisteredAt),
        nameof(PlayerDataModel.MissionsSeenAt),
        nameof(PlayerDataModel.Parties),
        nameof(PlayerDataModel.SelectedPartyId),
    ];

    private static readonly string[] HelperMembers =
    [
        nameof(PlayerDataModel.Name),
        nameof(PlayerDataModel.Comment),
        nameof(PlayerDataModel.Gender),
        nameof(PlayerDataModel.FavoriteMasterCharacterId),
        nameof(PlayerDataModel.Region),
        nameof(PlayerDataModel.RankExp),
        nameof(PlayerDataModel.RankLevel),
        nameof(PlayerDataModel.RegisteredAt),
        nameof(PlayerDataModel.Stamina),
        nameof(PlayerDataModel.EventStamina),
        nameof(PlayerDataModel.SelectedPartyId),
        nameof(PlayerDataModel.SelectedMultiPartyId),
        nameof(PlayerDataModel.SupportSlots),
        nameof(PlayerDataModel.Characters),
        nameof(PlayerDataModel.CharacterSequence),
        nameof(PlayerDataModel.StarterCharacters),
        nameof(PlayerDataModel.CompanionMasterCharacterId),
        nameof(PlayerDataModel.ManaBoards),
        nameof(PlayerDataModel.Weapons),
        nameof(PlayerDataModel.Equipments),
        nameof(PlayerDataModel.EquipmentSequence),
        nameof(PlayerDataModel.MemoryGems),
        nameof(PlayerDataModel.MemoryGemSequence),
    ];

    private static readonly string[] HelperUseMembers =
    [
        nameof(PlayerDataModel.Region),
        nameof(PlayerDataModel.HelperUses),
    ];

    private readonly MongoClient _client;
    private readonly IMongoCollection<AccountDataModel> _accounts;
    private readonly IMongoCollection<PlayerDataModel> _players;
    private readonly IMongoCollection<CounterDataModel> _counters;
    private readonly IMongoCollection<CalendarDataModel> _settings;
    private readonly IMongoCollection<DataTransferDataModel> _transfers;
    private readonly IMongoCollection<FriendshipDataModel> _friendships;
    private readonly IMongoCollection<CoopRoomDataModel> _coopRooms;
    private readonly IMongoCollection<NoticeDataModel> _notices;
    private readonly IMongoCollection<NoticeImageDataModel> _noticeImages;

    public MongoGameDatabaseProvider(string connectionString)
    {
        var url = MongoUrl.Create(connectionString);
        _client = new MongoClient(url);

        var database = _client.GetDatabase(url.DatabaseName ?? DefaultDatabaseName);
        _accounts = database.GetCollection<AccountDataModel>(AccountsCollectionName);
        _players = database.GetCollection<PlayerDataModel>(PlayersCollectionName);
        _counters = database.GetCollection<CounterDataModel>(CountersCollectionName);
        _settings = database.GetCollection<CalendarDataModel>(SettingsCollectionName);
        _transfers = database.GetCollection<DataTransferDataModel>(DataTransfersCollectionName);
        _friendships = database.GetCollection<FriendshipDataModel>(FriendshipsCollectionName);
        _coopRooms = database.GetCollection<CoopRoomDataModel>(CoopRoomsCollectionName);
        _notices = database.GetCollection<NoticeDataModel>(NoticesCollectionName);
        _noticeImages = database.GetCollection<NoticeImageDataModel>(NoticeImagesCollectionName);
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
        await _coopRooms.Indexes.CreateManyAsync(
            [
                new CreateIndexModel<CoopRoomDataModel>(
                    Builders<CoopRoomDataModel>.IndexKeys.Ascending(room => room.Number),
                    new CreateIndexOptions { Unique = true, Name = CoopRoomNumberIndexName }),
                new CreateIndexModel<CoopRoomDataModel>(
                    Builders<CoopRoomDataModel>.IndexKeys
                        .Ascending(room => room.MasterQuestChapterId)
                        .Ascending(room => room.Status)
                        .Descending(room => room.CheckedInAt),
                    new CreateIndexOptions { Name = CoopRoomListIndexName }),
                new CreateIndexModel<CoopRoomDataModel>(
                    Builders<CoopRoomDataModel>.IndexKeys.Ascending(room => room.Host.Number),
                    new CreateIndexOptions { Name = CoopRoomHostIndexName }),
            ],
            cancellationToken);
        await _notices.Indexes.CreateOneAsync(
            new CreateIndexModel<NoticeDataModel>(
                Builders<NoticeDataModel>.IndexKeys.Descending(notice => notice.StartsAtUtc),
                new CreateIndexOptions { Name = NoticeStartIndexName }),
            cancellationToken: cancellationToken);
        await _noticeImages.Indexes.CreateOneAsync(
            new CreateIndexModel<NoticeImageDataModel>(
                Builders<NoticeImageDataModel>.IndexKeys.Ascending(image => image.NoticeId),
                new CreateIndexOptions { Name = NoticeImageNoticeIndexName }),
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

    public async Task<DocumentSave> MoveAccountAsync(long from, AccountDataModel account)
    {
        var movingTo = $"moving-to-{account.Number}";
        await _accounts.UpdateOneAsync(
            existing => existing.Number == from,
            Builders<AccountDataModel>.Update
                .Set(existing => existing.Uuid, movingTo)
                .Set(existing => existing.MovingUuid, account.Uuid));
        await _accounts.InsertOneAsync(account);

        var left = await _accounts.DeleteOneAsync(existing => existing.Number == from && existing.Uuid == movingTo);
        if (left.DeletedCount == 1)
        {
            return DocumentSave.Saved;
        }

        await _accounts.DeleteOneAsync(existing => existing.Number == account.Number && existing.Uuid == account.Uuid);

        return DocumentSave.Conflict;
    }

    public Task ReplaceAccountAsync(AccountDataModel account) => _accounts.UpdateOneAsync(
        existing => existing.Number == account.Number,
        Builders<AccountDataModel>.Update
            .Set(existing => existing.Uuid, account.Uuid)
            .Unset(existing => existing.MovingUuid)
            .Set(existing => existing.DeviceId, account.DeviceId)
            .Set(existing => existing.DevicePublicKey, account.DevicePublicKey)
            .Set(existing => existing.RegisteredAt, account.RegisteredAt),
        new UpdateOptions { IsUpsert = true });

    public async Task<DataTransferDataModel?> GetDataTransferByNumberAsync(long number) =>
        await _transfers.Find(transfer => transfer.Number == number).FirstOrDefaultAsync();

    public async Task<DataTransferDataModel?> GetDataTransferByCodeAsync(string code) =>
        await _transfers.Find(transfer => transfer.Code == code).FirstOrDefaultAsync();

    public async Task<DataTransferDataModel?> GetDataTransferByTokenAsync(string token) =>
        await _transfers.Find(transfer => transfer.Token == token).FirstOrDefaultAsync();

    public Task<DocumentSave> SaveDataTransferAsync(DataTransferDataModel transfer) => _transfers.AddOrSaveAsync(transfer);

    public Task DeleteDataTransferAsync(long number) => _transfers.DeleteOneAsync(transfer => transfer.Number == number);

    public async Task<AccountDataModel?> GetAccountByUuidAsync(string uuid) =>
        await _accounts.Find(account => account.Uuid == uuid).FirstOrDefaultAsync()
            ?? await SettleMoveAsync(await _accounts.Find(account => account.MovingUuid == uuid).FirstOrDefaultAsync());

    public async Task<AccountDataModel?> GetAccountByNumberAsync(long number) =>
        await SettleMoveAsync(await _accounts.Find(account => account.Number == number).FirstOrDefaultAsync());

    public async Task<List<AccountDataModel>> ListAccountsAsync()
    {
        foreach (var moving in await _accounts.Find(account => account.MovingUuid != null).ToListAsync())
        {
            await SettleMoveAsync(moving);
        }

        return await _accounts.Find(account => account.MovingUuid == null).SortBy(account => account.Number).ToListAsync();
    }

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

    public Task<DocumentSave> UpdatePlayerAsync(PlayerDataModel player) => _players.SaveAsync(player);

    public Task<List<PlayerDataModel>> ListPlayerNamesAsync() =>
        _players.Find(FilterDefinition<PlayerDataModel>.Empty)
            .Project<PlayerDataModel>(Builders<PlayerDataModel>.Projection.Include(player => player.Name))
            .SortBy(player => player.Number)
            .ToListAsync();

    public Task<List<PlayerDataModel>> ListInviteesAsync(long inviter) =>
        _players
            .Find(Builders<PlayerDataModel>.Filter.Eq(player => player.InvitedBy, inviter))
            .Project<PlayerDataModel>(Builders<PlayerDataModel>.Projection.Include(player => player.QuestChapters))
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

    public Task<List<PlayerDataModel>> ListPlayerCardsAsync(IReadOnlyCollection<long> numbers) =>
        WithAccount(_players
                .Aggregate()
                .Match(Builders<PlayerDataModel>.Filter.In(player => player.Number, numbers)))
            .Sort(new BsonDocument("_id", 1))
            .Project<PlayerDataModel>(ProjectionOf(CardMembers))
            .ToListAsync();

    public Task<List<PlayerDataModel>> ListSuggestedPlayerCardsAsync(IReadOnlyCollection<long> excluded, int? nearRank, int limit)
    {
        var rankLevel = new BsonDocument("$max", new BsonArray { new BsonDocument("$ifNull", new BsonArray { ElementOf(nameof(PlayerDataModel.RankLevel)), 1 }), 1 });
        var rankOrder = nearRank is { } rank
            ? new BsonDocument("$abs", new BsonDocument("$subtract", new BsonArray { rankLevel, rank }))
            : new BsonDocument("$subtract", new BsonArray { 0, rankLevel });
        var lastSeen = new BsonDocument("$ifNull", new BsonArray
        {
            ElementOf(nameof(PlayerDataModel.MissionsSeenAt)),
            ElementOf(nameof(PlayerDataModel.RegisteredAt)),
        });

        return WithAccount(_players
                .Aggregate()
                .Match(Builders<PlayerDataModel>.Filter.And(
                    Builders<PlayerDataModel>.Filter.Nin(player => player.Number, excluded),
                    Builders<PlayerDataModel>.Filter.Gt(player => player.Name, string.Empty))))
            .AppendStage<BsonDocument>(new BsonDocument("$addFields", new BsonDocument
            {
                { RankOrderField, rankOrder },
                { LastSeenField, lastSeen },
            }))
            .Sort(new BsonDocument
            {
                { RankOrderField, 1 },
                { LastSeenField, -1 },
                { "_id", 1 },
            })
            .Limit(limit)
            .Project<PlayerDataModel>(ProjectionOf(CardMembers))
            .ToListAsync();
    }

    public Task<List<PlayerDataModel>> ListFriendHelpersAsync(IReadOnlyCollection<long> numbers) =>
        _players
            .Find(Builders<PlayerDataModel>.Filter.In(player => player.Number, numbers))
            .Project<PlayerDataModel>(ProjectionOf(HelperMembers))
            .SortBy(player => player.Number)
            .ToListAsync();

    public async Task<PlayerDataModel?> GetHelperUsesAsync(long number) =>
        await _players
            .Find(player => player.Number == number)
            .Project<PlayerDataModel>(ProjectionOf(HelperUseMembers))
            .FirstOrDefaultAsync();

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

    public Task DeleteFriendshipsOfAsync(long number) =>
        _friendships.DeleteManyAsync(Builders<FriendshipDataModel>.Filter.Or(
            Builders<FriendshipDataModel>.Filter.Eq(friendship => friendship.Applicant, number),
            Builders<FriendshipDataModel>.Filter.Eq(friendship => friendship.Target, number)));

    public async Task<bool> InsertCoopRoomAsync(CoopRoomDataModel room)
    {
        try
        {
            await _coopRooms.InsertOneAsync(room);

            return true;
        }
        catch (MongoWriteException exception) when (exception.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }

    public async Task<CoopRoomDataModel?> GetCoopRoomAsync(string id) =>
        await _coopRooms.Find(room => room.Id == id).FirstOrDefaultAsync();

    public async Task<CoopRoomDataModel?> GetCoopRoomByNumberAsync(int number) =>
        await _coopRooms.Find(room => room.Number == number).FirstOrDefaultAsync();

    public Task<List<CoopRoomDataModel>> ListOpenCoopRoomsAsync(long? masterQuestChapterId, long checkedInSince, int limit) =>
        _coopRooms
            .Find(room => (masterQuestChapterId == null || room.MasterQuestChapterId == masterQuestChapterId)
                && room.Status == OpenCoopRoomStatus
                && room.CheckedInAt >= checkedInSince)
            .SortByDescending(room => room.CheckedInAt)
            .Limit(limit)
            .ToListAsync();

    public Task<DocumentSave> SaveCoopRoomAsync(CoopRoomDataModel room) => _coopRooms.SaveAsync(room);

    public Task CloseCoopRoomsHostedByAsync(long host) =>
        _coopRooms.ChangeManyAsync(
            room => room.Host.Number == host && room.Status != ClosedCoopRoomStatus,
            Builders<CoopRoomDataModel>.Update.Set(room => room.Status, ClosedCoopRoomStatus));

    public Task DeleteCoopRoomsCheckedInBeforeAsync(long checkedInBefore) =>
        _coopRooms.DeleteManyAsync(room => room.CheckedInAt < checkedInBefore);

    public async Task<CalendarDataModel?> GetCalendarAsync() =>
        await _settings.Find(calendar => calendar.Id == CalendarSettingId).FirstOrDefaultAsync();

    public Task<DocumentSave> SaveCalendarAsync(CalendarDataModel calendar) =>
        _settings.AddOrSaveAsync(calendar with { Id = CalendarSettingId });

    public Task<List<NoticeDataModel>> ListNoticesAsync(CancellationToken cancellationToken = default) =>
        _notices.Find(FilterDefinition<NoticeDataModel>.Empty)
            .SortByDescending(notice => notice.StartsAtUtc)
            .ToListAsync(cancellationToken);

    public Task<List<NoticeDataModel>> ListActiveNoticesAsync(DateTime utcNow, CancellationToken cancellationToken = default) =>
        _notices.Find(notice => notice.StartsAtUtc <= utcNow && (notice.EndsAtUtc == null || notice.EndsAtUtc > utcNow))
            .SortByDescending(notice => notice.StartsAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<NoticeDataModel?> GetNoticeAsync(string id, CancellationToken cancellationToken = default) =>
        await _notices.Find(notice => notice.Id == id).FirstOrDefaultAsync(cancellationToken);

    public Task InsertNoticeAsync(NoticeDataModel notice, CancellationToken cancellationToken = default) =>
        _notices.InsertOneAsync(notice, cancellationToken: cancellationToken);

    public async Task<bool> ReplaceNoticeAsync(NoticeDataModel notice, CancellationToken cancellationToken = default) =>
        (await _notices.UpdateOneAsync(
            stored => stored.Id == notice.Id,
            Builders<NoticeDataModel>.Update
                .Set(stored => stored.Title, notice.Title)
                .Set(stored => stored.Html, notice.Html)
                .Set(stored => stored.StartsAtUtc, notice.StartsAtUtc)
                .Set(stored => stored.EndsAtUtc, notice.EndsAtUtc),
            cancellationToken: cancellationToken)).MatchedCount == 1;

    public async Task<bool> DeleteNoticeAsync(string id, CancellationToken cancellationToken = default)
    {
        var deleted = await _notices.DeleteOneAsync(notice => notice.Id == id, cancellationToken);
        await _noticeImages.DeleteManyAsync(image => image.NoticeId == id, cancellationToken);

        return deleted.DeletedCount == 1;
    }

    public Task InsertNoticeImageAsync(NoticeImageDataModel image, CancellationToken cancellationToken = default) =>
        _noticeImages.InsertOneAsync(image, cancellationToken: cancellationToken);

    public Task DeleteNoticeImagesAsync(string noticeId, IReadOnlyList<string> imageIds, CancellationToken cancellationToken = default) =>
        _noticeImages.DeleteManyAsync(image => image.NoticeId == noticeId && imageIds.Contains(image.Id), cancellationToken);

    public async Task<NoticeImageDataModel?> GetNoticeImageAsync(string noticeId, string imageId, CancellationToken cancellationToken = default) =>
        await _noticeImages.Find(image => image.Id == imageId && image.NoticeId == noticeId).FirstOrDefaultAsync(cancellationToken);

    public Task<List<string>> ListNoticeImageIdsAsync(string noticeId, CancellationToken cancellationToken = default) =>
        _noticeImages.Find(image => image.NoticeId == noticeId).Project(image => image.Id).ToListAsync(cancellationToken);

    public void Dispose() => _client.Dispose();

    private static IAggregateFluent<BsonDocument> WithAccount(IAggregateFluent<PlayerDataModel> players) => players
        .AppendStage<BsonDocument>(new BsonDocument("$lookup", new BsonDocument
        {
            { "from", AccountsCollectionName },
            { "localField", "_id" },
            { "foreignField", "_id" },
            { "as", AccountsField },
        }))
        .Match(new BsonDocument(AccountsField, new BsonDocument("$ne", new BsonArray())));

    private static string ElementOf(string memberName) => "$" + ElementNameOf(memberName);

    private static string ElementNameOf(string memberName) =>
        BsonClassMap.LookupClassMap(typeof(PlayerDataModel)).GetMemberMap(memberName).ElementName;

    private static BsonDocument ProjectionOf(IEnumerable<string> memberNames) =>
        new(memberNames.Select(memberName => new BsonElement(ElementNameOf(memberName), 1)));

    private async Task<AccountDataModel?> SettleMoveAsync(AccountDataModel? account)
    {
        if (account?.MovingUuid is not { } uuid)
        {
            return account;
        }

        var movingBack = $"moving-back-to-{account.Number}";
        var claim = await _accounts.UpdateOneAsync(
            existing => existing.Number == account.Number && existing.MovingUuid == uuid,
            Builders<AccountDataModel>.Update.Set(existing => existing.Uuid, movingBack));
        if (claim.MatchedCount == 0)
        {
            return await GetAccountByNumberAsync(account.Number);
        }

        var moved = await _accounts.Find(other => other.Uuid == uuid && other.Number != account.Number).FirstOrDefaultAsync();
        if (moved is not null)
        {
            if (await _players.Find(player => player.Number == moved.Number).AnyAsync())
            {
                await _accounts.DeleteOneAsync(existing => existing.Number == account.Number && existing.Uuid == movingBack);

                return null;
            }

            await _accounts.DeleteOneAsync(existing => existing.Number == moved.Number && existing.Uuid == uuid);
        }

        await _accounts.UpdateOneAsync(
            existing => existing.Number == account.Number && existing.Uuid == movingBack,
            Builders<AccountDataModel>.Update.Set(existing => existing.Uuid, uuid).Unset(existing => existing.MovingUuid));

        return account with { Uuid = uuid, MovingUuid = null };
    }
}
