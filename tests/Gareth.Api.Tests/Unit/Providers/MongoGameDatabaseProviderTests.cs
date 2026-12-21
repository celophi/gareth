using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Gareth.Api.Tests.Unit.Providers;

public sealed class MongoGameDatabaseProviderTests : IClassFixture<MongoDbContainerFixture>, IAsyncLifetime
{
    private readonly string _connectionString;
    private readonly MongoGameDatabaseProvider _database;

    private readonly AccountDataModel _account = new()
    {
        Number = 1,
        Uuid = Defaults.Uuid,
        DeviceId = Defaults.DeviceId,
        DevicePublicKey = Defaults.DevicePublicKey,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly PlayerDataModel _player = new()
    {
        Number = 1,
        Name = "Quilta",
        Gender = 2,
        CompletedTutorialIds = [14001000001, 14001000002],
        Equipments =
        [
            new EquipmentDataModel
            {
                EquipmentId = "e00000001",
                MasterEquipmentId = 3001001101,
                Rarity = 3,
                MasterEquipmentMainOptionId = 3004010101,
                SubOptions = [new() { MasterEquipmentSubOptionId = 3006010101, Value = 26, IsDefault = true, IsHighStatus = true }],
                RegisteredAt = Defaults.RegisteredAtUnixSeconds,
            },
        ],
        EquipmentSequence = 1,
        Items = [new() { MasterId = 1050001, Quantity = 36 }],
        Points = [new() { MasterId = 401010001, Quantity = 1000 }],
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public MongoGameDatabaseProviderTests(MongoDbContainerFixture mongoDb)
    {
        _connectionString = mongoDb.ConnectionStringFor($"gareth-tests-{Guid.NewGuid():N}");
        _database = new MongoGameDatabaseProvider(_connectionString);
    }

    public ValueTask InitializeAsync() => new(_database.InitializeAsync(TestContext.Current.CancellationToken));

    public async ValueTask DisposeAsync()
    {
        using var client = new MongoClient(_connectionString);
        await client.DropDatabaseAsync(MongoUrl.Create(_connectionString).DatabaseName);
        _database.Dispose();
    }

    [Fact(DisplayName = "Mongo game database provider should hand out account numbers from 1 in order")]
    public async Task Test1()
    {
        Given("one account number was already handed out");
        await _database.NextAccountNumberAsync();

        When("I take the next account number");
        var number = await _database.NextAccountNumberAsync();

        Then("I expect it to be 2");
        number.Should().Be(2);
    }

    [Fact(DisplayName = "Mongo game database provider should return a stored account by its uuid")]
    public async Task Test2()
    {
        Given("an account is stored");
        await _database.InsertAccountAsync(_account);

        When("I get the account by its uuid");
        var account = await _database.GetAccountByUuidAsync(Defaults.Uuid);

        Then("I expect the stored account");
        account.Should().BeEquivalentTo(_account);
    }

    [Fact(DisplayName = "Mongo game database provider should return a stored account by its number")]
    public async Task Test3()
    {
        Given("an account is stored");
        await _database.InsertAccountAsync(_account);

        When("I get the account by its number");
        var account = await _database.GetAccountByNumberAsync(1);

        Then("I expect the stored account");
        account.Should().BeEquivalentTo(_account);
    }

    [Fact(DisplayName = "Mongo game database provider should return null when no account has the uuid")]
    public async Task Test4()
    {
        When("I get an account that was never stored");
        var account = await _database.GetAccountByUuidAsync(Defaults.Uuid);

        Then("I expect no account");
        account.Should().BeNull();
    }

    [Fact(DisplayName = "Mongo game database provider should refuse a second account with the same uuid")]
    public async Task Test5()
    {
        Given("an account is stored");
        await _database.InsertAccountAsync(_account);

        When("I insert another account with the same uuid");
        var insert = () => _database.InsertAccountAsync(_account with { Number = 2 });

        Then("I expect a duplicate key error");
        (await insert.Should().ThrowAsync<MongoWriteException>())
            .Which.WriteError.Category.Should().Be(ServerErrorCategory.DuplicateKey);
    }

    [Fact(DisplayName = "Mongo game database provider should list and count the accounts in number order")]
    public async Task Test6()
    {
        Given("two accounts are stored, the second one first");
        await _database.InsertAccountAsync(_account with { Number = 2, Uuid = "b2c3d4e5f60718293a4b5c6d7e8f90a1" });
        await _database.InsertAccountAsync(_account);

        When("I list the accounts");
        var accounts = await _database.ListAccountsAsync();

        Then("I expect both accounts in number order");
        accounts.Select(account => account.Number).Should().Equal(1, 2);

        Then("I expect the count to agree");
        (await _database.CountAccountsAsync()).Should().Be(2);
    }

    [Fact(DisplayName = "Mongo game database provider should keep accounts and numbering when initialized again")]
    public async Task Test7()
    {
        Given("an account number was handed out and its account stored");
        await _database.NextAccountNumberAsync();
        await _database.InsertAccountAsync(_account);

        When("I initialize the database again, as a restart does");
        await _database.InitializeAsync(TestContext.Current.CancellationToken);

        Then("I expect the account to still be there");
        (await _database.CountAccountsAsync()).Should().Be(1);

        Then("I expect the numbering to continue");
        (await _database.NextAccountNumberAsync()).Should().Be(2);
    }

    [Fact(DisplayName = "Mongo game database provider should store accounts with the number as the id and camel case fields")]
    public async Task Test8()
    {
        When("I insert an account");
        await _database.InsertAccountAsync(_account);

        Then("I expect the stored document to have the following shape");
        var document = await ReadSingleDocumentAsync("accounts");
        document.Names.Should().Equal("_id", "uuid", "deviceId", "devicePublicKey", "registeredAt");
        document["_id"].AsInt64.Should().Be(1);
    }

    [Fact(DisplayName = "Mongo game database provider should store a player only if it is absent")]
    public async Task Test9()
    {
        Given("a player is stored");
        await _database.InsertPlayerIfAbsentAsync(_player);

        When("I store a different player with the same number");
        var inserted = await _database.InsertPlayerIfAbsentAsync(_player with { Name = "Someone else" });

        Then("I expect the second insert to be refused");
        inserted.Should().BeFalse();

        Then("I expect the first player to be kept");
        (await _database.GetPlayerByNumberAsync(1)).Should().BeEquivalentTo(_player);
    }

    [Fact(DisplayName = "Mongo game database provider should report that a new player was stored")]
    public async Task Test10()
    {
        When("I store a new player");
        var inserted = await _database.InsertPlayerIfAbsentAsync(_player);

        Then("I expect the insert to succeed");
        inserted.Should().BeTrue();
    }

    [Fact(DisplayName = "Mongo game database provider should list the players in number order")]
    public async Task Test11()
    {
        Given("two players are stored, the second one first");
        await _database.InsertPlayerIfAbsentAsync(_player with { Number = 2 });
        await _database.InsertPlayerIfAbsentAsync(_player);

        When("I list the players");
        var players = await _database.ListPlayersAsync();

        Then("I expect both players in number order");
        players.Select(player => player.Number).Should().Equal(1, 2);
    }

    [Fact(DisplayName = "Mongo game database provider should store players with the number as the id and camel case fields")]
    public async Task Test12()
    {
        When("I store a player");
        await _database.InsertPlayerIfAbsentAsync(_player);

        Then("I expect the stored document to have the following shape");
        var document = await ReadSingleDocumentAsync("players");
        document.Names.Should().Equal(
            "_id", "name", "comment", "gender", "favoriteMasterCharacterId", "completedTutorialIds", "characters",
            "parties", "selectedPartyId", "multiParties", "selectedMultiPartyId", "supportSlots", "questChapters", "lotteries", "characterSequence", "equipments", "equipmentSequence",
            "memoryGems", "memoryGemSequence", "items", "points", "manaBoards", "questBattle", "lastPaidQuestDrops", "loginBonuses", "gems", "exchanges", "region", "extendCharacterCount",
            "extendMemoryGemCount", "extendEquipmentCount", "gifts", "starterCharacters", "rankExp", "rankLevel", "weapons", "stamina", "eventStamina", "registeredAt", "missions", "bingoSheets", "missionsSeenAt",
            "titleIds", "abysses", "episodeTickets", "rankings", "rankingParties", "version");
        document["_id"].AsInt64.Should().Be(1);
        document["items"].AsBsonArray.Single().AsBsonDocument.Names.Should().Equal("masterId", "quantity");
    }

    [Fact(DisplayName = "Mongo game database provider should save a player read at the stored version, and store the next version")]
    public async Task Test13()
    {
        Given("a player stored at version 4");
        await _database.InsertPlayerIfAbsentAsync(_player with { Version = 4 });

        When("I save a change read at version 4");
        var save = await _database.UpdatePlayerAsync(_player with { Name = "Changed", Version = 4 });

        Then("I expect it saved at version 5");
        save.Should().Be(PlayerSave.Saved);
        var stored = await _database.GetPlayerByNumberAsync(1);
        stored!.Name.Should().Be("Changed");
        stored.Version.Should().Be(5);
    }

    [Fact(DisplayName = "Mongo game database provider should refuse a save read at an older version, and keep the stored player")]
    public async Task Test14()
    {
        Given("a player stored at version 5");
        await _database.InsertPlayerIfAbsentAsync(_player with { Version = 5 });

        When("I save a change read at version 4");
        var save = await _database.UpdatePlayerAsync(_player with { Name = "Changed", Version = 4 });

        Then("I expect a conflict and the stored player unchanged");
        save.Should().Be(PlayerSave.Conflict);
        (await _database.GetPlayerByNumberAsync(1)).Should().BeEquivalentTo(_player with { Version = 5 });
    }

    [Fact(DisplayName = "Mongo game database provider should save a player stored before versions, read as version 0")]
    public async Task Test15()
    {
        Given("a player stored without a version field");
        await _database.InsertPlayerIfAbsentAsync(_player);
        await PlayersCollection().UpdateOneAsync(
            new BsonDocument("_id", 1L),
            new BsonDocument("$unset", new BsonDocument("version", "")),
            cancellationToken: TestContext.Current.CancellationToken);

        When("I save a change read as version 0");
        var save = await _database.UpdatePlayerAsync(_player with { Name = "Changed" });

        Then("I expect it saved at version 1");
        save.Should().Be(PlayerSave.Saved);
        (await _database.GetPlayerByNumberAsync(1))!.Version.Should().Be(1);
    }

    private IMongoCollection<BsonDocument> PlayersCollection()
    {
        var client = new MongoClient(_connectionString);

        return client.GetDatabase(MongoUrl.Create(_connectionString).DatabaseName).GetCollection<BsonDocument>("players");
    }

    private async Task<BsonDocument> ReadSingleDocumentAsync(string collectionName)
    {
        using var client = new MongoClient(_connectionString);

        return await client.GetDatabase(MongoUrl.Create(_connectionString).DatabaseName)
            .GetCollection<BsonDocument>(collectionName)
            .Find(FilterDefinition<BsonDocument>.Empty)
            .SingleAsync(TestContext.Current.CancellationToken);
    }
}
