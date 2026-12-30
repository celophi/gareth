using System.Globalization;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Gareth.Infrastructure.Tests.Providers.Database;

public sealed partial class MongoGameDatabaseProviderTests : IClassFixture<MongoDbContainerFixture>, IAsyncLifetime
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

    [Fact(DisplayName = "Mongo game database provider should list the players' names in number order, without the rest of each player")]
    public async Task Test11()
    {
        Given("two players are stored, the second one first");
        await _database.InsertPlayerIfAbsentAsync(_player with { Number = 2, Name = "Quilto" });
        await _database.InsertPlayerIfAbsentAsync(_player);

        When("I list the players' names");
        var players = await _database.ListPlayerNamesAsync();

        Then("I expect both names in number order, and none of the players' equipment loaded");
        players.Select(player => (player.Number, player.Name)).Should().Equal((1L, "Quilta"), (2L, "Quilto"));
        players.Should().OnlyContain(player => player.Equipments.Count == 0);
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
            "memoryGems", "memoryGemSequence", "items", "points", "manaBoards", "questBattle", "lastPaidQuestDrops", "loginBonuses", "gems", "gemSpends", "exchanges", "region", "extendCharacterCount",
            "extendMemoryGemCount", "extendEquipmentCount", "gifts", "giftSequence", "launchBonusesIssued", "starterCharacters", "companionMasterCharacterId", "rankExp", "rankLevel", "weapons", "stamina", "eventStamina", "registeredAt", "missions", "bingoSheets", "missionsSeenAt",
            "titleIds", "stampGroupIds", "abysses", "episodeTickets", "rankings", "rankingParties", "linkLevels", "weaponLevels", "helperUses", "invitedBy",
            "inviteRewards", "version");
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
        save.Should().Be(DocumentSave.Saved);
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
        save.Should().Be(DocumentSave.Conflict);
        (await _database.GetPlayerByNumberAsync(1)).Should().BeEquivalentTo(_player with { Version = 5 });
    }

    [Fact(DisplayName = "Mongo game database provider should keep no game date until one is saved")]
    public async Task Test15()
    {
        When("I read the game date of a new database");
        var calendar = await _database.GetCalendarAsync();

        Then("I expect none");
        calendar.Should().BeNull();
    }

    [Fact(DisplayName = "Mongo game database provider should keep only the last game date saved")]
    public async Task Test16()
    {
        Given("a game date saved");
        await _database.SaveCalendarAsync(new CalendarDataModel { ShiftWeeks = 10, EarlierShiftWeeks = [0] });

        When("I save another");
        await _database.SaveCalendarAsync(new CalendarDataModel { ShiftWeeks = 235, EarlierShiftWeeks = [10, 0], Version = 1 });

        Then("I expect the last one read back, under the calendar setting");
        (await _database.GetCalendarAsync()).Should().BeEquivalentTo(new CalendarDataModel { Id = "calendar", ShiftWeeks = 235, EarlierShiftWeeks = [10, 0], Version = 2 });
    }

    [Fact(DisplayName = "Mongo game database provider should save a player stored before versions, read as version 0")]
    public async Task Test17()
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
        save.Should().Be(DocumentSave.Saved);
        (await _database.GetPlayerByNumberAsync(1))!.Version.Should().Be(1);
    }

    [Fact(DisplayName = "Mongo game database provider should keep the fields it does not know when it saves a player")]
    public async Task Test18()
    {
        Given("a player stored with a field from a later version of Gareth");
        await _database.InsertPlayerIfAbsentAsync(_player);
        await PlayersCollection().UpdateOneAsync(
            new BsonDocument("_id", 1L),
            new BsonDocument("$set", new BsonDocument("laterPart", new BsonDocument("kept", true))),
            cancellationToken: TestContext.Current.CancellationToken);

        When("I save a change");
        var save = await _database.UpdatePlayerAsync(_player with { Name = "Changed" });

        Then("I expect the change saved and the unknown field kept");
        save.Should().Be(DocumentSave.Saved);
        var document = await ReadSingleDocumentAsync("players");
        document["name"].AsString.Should().Be("Changed");
        document["laterPart"].AsBsonDocument["kept"].AsBoolean.Should().BeTrue();
    }

    [Fact(DisplayName = "Mongo game database provider should list only the players with a best run in the event, with only what a ranking shows")]
    public async Task Test19()
    {
        Given("a player with a best run in event 5, one with a run in another event, and one entered in event 5 with no run");
        static RankingDataModel Ranking(long masterEventId, bool hasRun) => new()
        {
            MasterEventId = masterEventId,
            Best = hasRun ? new RankingRunDataModel { TotalScore = 9000, AchievedAt = Defaults.RegisteredAtUnixSeconds } : null,
        };
        await _database.InsertPlayerIfAbsentAsync(_player with { RankExp = 40, RankLevel = 3, Rankings = [Ranking(4, true), Ranking(5, true)] });
        await _database.InsertPlayerIfAbsentAsync(_player with { Number = 2, Rankings = [Ranking(4, true)] });
        await _database.InsertPlayerIfAbsentAsync(_player with { Number = 3, Rankings = [Ranking(5, false)] });

        When("I list the players ranked in event 5");
        var players = await _database.ListRankedPlayersAsync(5);

        Then("I expect the first player, with its profile, rank and that event's record only");
        var ranked = players.Should().ContainSingle().Subject;
        ranked.Should().Match<PlayerDataModel>(player =>
            player.Number == 1 && player.Name == "Quilta" && player.RankExp == 40 && player.RankLevel == 3
            && player.RegisteredAt == Defaults.RegisteredAtUnixSeconds);
        ranked.Rankings.Should().ContainSingle().Which.Best!.TotalScore.Should().Be(9000);
        ranked.Equipments.Should().BeEmpty();
        ranked.Items.Should().BeEmpty();
    }

    [Fact(DisplayName = "Mongo game database provider should move an account to a new number and keep its uuid")]
    public async Task Test20()
    {
        Given("an account is stored under number 1");
        await _database.InsertAccountAsync(_account);

        When("I move it to number 7");
        await _database.MoveAccountAsync(1, _account with { Number = 7 });

        Then("I expect the uuid to find it under number 7 only");
        (await _database.GetAccountByUuidAsync(_account.Uuid)).Should().BeEquivalentTo(_account with { Number = 7 });
        (await _database.GetAccountByNumberAsync(1)).Should().BeNull();
        (await _database.CountAccountsAsync()).Should().Be(1);
    }

    [Fact(DisplayName = "Mongo game database provider should replace an account under its number with a new uuid and key")]
    public async Task Test21()
    {
        Given("an account is stored under number 1");
        await _database.InsertAccountAsync(_account);

        When("I replace it with the new phone's uuid and key");
        var transferred = _account with { Uuid = "11111111222233334444555555555555", DeviceId = "new-phone" };
        await _database.ReplaceAccountAsync(transferred);

        Then("I expect the new uuid to find it and the old one not to");
        (await _database.GetAccountByUuidAsync(transferred.Uuid)).Should().BeEquivalentTo(transferred);
        (await _database.GetAccountByUuidAsync(_account.Uuid)).Should().BeNull();
        (await _database.CountAccountsAsync()).Should().Be(1);
    }

    [Fact(DisplayName = "Mongo game database provider should add an account on replace when its number has none")]
    public async Task Test22()
    {
        When("I replace an account that is not stored");
        await _database.ReplaceAccountAsync(_account);

        Then("I expect it stored");
        (await _database.GetAccountByNumberAsync(_account.Number)).Should().BeEquivalentTo(_account);
    }

    [Fact(DisplayName = "Mongo game database provider should find a data transfer by number")]
    public async Task Test23()
    {
        Given("a verified data transfer is stored");
        var transfer = VerifiedTransfer();
        await _database.SaveDataTransferAsync(transfer);

        When("I look it up by number");
        var found = await _database.GetDataTransferByNumberAsync(3);

        Then("I expect the same transfer");
        found.Should().BeEquivalentTo(transfer with { Version = 1 });
    }

    [Fact(DisplayName = "Mongo game database provider should find a data transfer by code")]
    public async Task Test24()
    {
        Given("a verified data transfer is stored");
        var transfer = VerifiedTransfer();
        await _database.SaveDataTransferAsync(transfer);

        When("I look it up by code");
        var found = await _database.GetDataTransferByCodeAsync("DCBAFEHGJKLM");

        Then("I expect the same transfer");
        found.Should().BeEquivalentTo(transfer with { Version = 1 });
    }

    [Fact(DisplayName = "Mongo game database provider should find a data transfer by token")]
    public async Task Test25()
    {
        Given("a verified data transfer is stored");
        var transfer = VerifiedTransfer();
        await _database.SaveDataTransferAsync(transfer);

        When("I look it up by token");
        var found = await _database.GetDataTransferByTokenAsync("token-1");

        Then("I expect the same transfer");
        found.Should().BeEquivalentTo(transfer with { Version = 1 });
    }

    [Fact(DisplayName = "Mongo game database provider should delete a data transfer by number")]
    public async Task Test26()
    {
        Given("a data transfer is stored for number 3");
        await _database.SaveDataTransferAsync(new DataTransferDataModel { Number = 3, Code = "DCBAFEHGJKLM" });

        When("I delete it");
        await _database.DeleteDataTransferAsync(3);

        Then("I expect it gone");
        (await _database.GetDataTransferByNumberAsync(3)).Should().BeNull();
    }

    [Fact(DisplayName = "Mongo game database provider should keep one data transfer per number, replacing the older code")]
    public async Task Test27()
    {
        Given("a data transfer is stored for number 3");
        await _database.SaveDataTransferAsync(new DataTransferDataModel { Number = 3, Code = "OLDCODE00000" });

        When("I save a renewed code for number 3");
        await _database.SaveDataTransferAsync(new DataTransferDataModel { Number = 3, Code = "NEWCODE00000", Version = 1 });

        Then("I expect only the new code to be found");
        (await _database.GetDataTransferByCodeAsync("OLDCODE00000")).Should().BeNull();
        (await _database.GetDataTransferByNumberAsync(3))!.Code.Should().Be("NEWCODE00000");
    }

    [Fact(DisplayName = "Mongo game database provider should store a friendship under its id and refuse a second one for the same pair")]
    public async Task Test28()
    {
        Given("player 1 applied to player 2");
        var first = await _database.InsertFriendshipAsync(Friendship("one", 1, 2));

        When("player 2 applies to player 1 too");
        var second = await _database.InsertFriendshipAsync(Friendship("two", 2, 1));

        Then("I expect only the first stored, with camel case fields");
        first.Should().BeTrue();
        second.Should().BeFalse();
        var document = await ReadSingleDocumentAsync("friendships");
        document.Names.Should().Equal("_id", "pair", "applicant", "target", "appliedAt", "approvedAt");
        document["_id"].AsString.Should().Be("one");
    }

    [Fact(DisplayName = "Mongo game database provider should approve a waiting friendship")]
    public async Task Test29()
    {
        Given("player 1 applied to player 2, player 3 applied to player 1, and players 2 and 3 are unrelated to it");
        await InsertThreeFriendshipsAsync();

        When("I approve the second");
        var result = await _database.ApproveFriendshipAsync("two", Defaults.UtcNowUnixSeconds);

        Then("I expect it approved");
        result.Should().BeTrue();
    }

    [Fact(DisplayName = "Mongo game database provider should approve a friendship only once")]
    public async Task Test30()
    {
        Given("player 1 applied to player 2, player 3 applied to player 1, and players 2 and 3 are unrelated to it, and the second approved");
        await InsertThreeFriendshipsAsync();
        await _database.ApproveFriendshipAsync("two", Defaults.UtcNowUnixSeconds);

        When("I approve it again");
        var result = await _database.ApproveFriendshipAsync("two", Defaults.UtcNowUnixSeconds + 1);

        Then("I expect it not approved again");
        result.Should().BeFalse();
    }

    [Fact(DisplayName = "Mongo game database provider should delete a friendship")]
    public async Task Test31()
    {
        Given("player 1 applied to player 2, player 3 applied to player 1, and players 2 and 3 are unrelated to it");
        await InsertThreeFriendshipsAsync();

        When("I delete the first");
        var result = await _database.DeleteFriendshipAsync("one");

        Then("I expect it deleted");
        result.Should().BeTrue();
    }

    [Fact(DisplayName = "Mongo game database provider should delete a friendship only once")]
    public async Task Test32()
    {
        Given("player 1 applied to player 2, player 3 applied to player 1, and players 2 and 3 are unrelated to it, and the first deleted");
        await InsertThreeFriendshipsAsync();
        await _database.DeleteFriendshipAsync("one");

        When("I delete it again");
        var result = await _database.DeleteFriendshipAsync("one");

        Then("I expect nothing deleted");
        result.Should().BeFalse();
    }

    [Fact(DisplayName = "Mongo game database provider should list a player's friendships both ways")]
    public async Task Test33()
    {
        Given("player 1 applied to player 2, player 3 applied to player 1, and players 2 and 3 are unrelated to it, the second approved and the first deleted");
        await InsertThreeFriendshipsAsync();
        await _database.ApproveFriendshipAsync("two", Defaults.UtcNowUnixSeconds);
        await _database.DeleteFriendshipAsync("one");

        When("I list player 1's friendships");
        var result = await _database.ListFriendshipsAsync(1);

        Then("I expect only the approved friendship");
        result.Should().ContainSingle().Which.Should().Be(Friendship("two", 3, 1) with { ApprovedAt = Defaults.UtcNowUnixSeconds });
    }

    [Fact(DisplayName = "Mongo game database provider should load player cards with only the fields a profile shows")]
    public async Task Test34()
    {
        Given("three players, the second with a titled party and a time last seen");
        await InsertPlayingAsync(_player);
        await InsertPlayingAsync(_player with
        {
            Number = 2,
            Name = "Quilto",
            RankLevel = 7,
            Parties = [new PartyDataModel { PartyId = 2, MasterUserTitleId = 15001010002 }],
            SelectedPartyId = 2,
            MissionsSeenAt = Defaults.UtcNowUnixSeconds,
        });
        await InsertPlayingAsync(_player with { Number = 3, Name = "Quilte" });

        When("I load the cards of players 2 and 3");
        var some = await _database.ListPlayerCardsAsync([3, 2]);

        Then("I expect the asked players in number order, with their party and last seen time, and no equipment");
        some.Select(player => player.Name).Should().Equal("Quilto", "Quilte");
        some[0].RankLevel.Should().Be(7);
        some[0].Parties!.Single().MasterUserTitleId.Should().Be(15001010002);
        some[0].SelectedPartyId.Should().Be(2);
        some[0].MissionsSeenAt.Should().Be(Defaults.UtcNowUnixSeconds);
        some.Should().OnlyContain(player => player.Equipments.Count == 0 && player.Items.Count == 0);
    }

    [Fact(DisplayName = "Mongo game database provider should suggest players nearest a rank, then seen most recently, leaving out the excluded and stopping at the limit")]
    public async Task Test35()
    {
        Given("players at ranks 1 (none stored), 3, 5, 5 and 9, seen at different times, one never seen since it registered");
        await InsertSuggestablePlayersAsync();

        When("I ask for three players near rank 4, leaving out player 2");
        var near = await _database.ListSuggestedPlayerCardsAsync([2], 4, 3);

        Then("I expect the two rank 5 players, the more recently seen first, then the one with no rank stored before rank 9");
        near.Select(player => player.Number).Should().Equal(4L, 3L, 1L);

        Then("I expect only the card fields loaded");
        near[0].Name.Should().Be("FiveNew");
        near[0].MissionsSeenAt.Should().Be(SeenDaysAgo(2));
        near.Should().OnlyContain(player => player.Equipments.Count == 0 && player.Items.Count == 0);
    }

    [Fact(DisplayName = "Mongo game database provider should suggest the highest ranked players, then seen most recently, when no rank is given, leaving out the excluded and stopping at the limit")]
    public async Task Test36()
    {
        Given("players at ranks 1 (none stored), 3, 5, 5 and 9, seen at different times, one never seen since it registered");
        await InsertSuggestablePlayersAsync();

        When("I ask for three players without a rank, leaving out player 5");
        var top = await _database.ListSuggestedPlayerCardsAsync([5], null, 3);

        Then("I expect the two rank 5 players, the more recently seen first, then rank 3");
        top.Select(player => player.Number).Should().Equal(4L, 3L, 2L);
    }

    [Fact(DisplayName = "Mongo game database provider should suggest a player with no rank stored as nearest rank 1")]
    public async Task Test37()
    {
        Given("players at ranks 1 (none stored), 3, 5, 5 and 9, seen at different times, one never seen since it registered");
        await InsertSuggestablePlayersAsync();

        When("I ask for one player near rank 1");
        var nearOne = await _database.ListSuggestedPlayerCardsAsync([], 1, 1);

        Then("I expect the one with no rank stored");
        nearOne.Select(player => player.Number).Should().Equal(1L);
    }

    [Fact(DisplayName = "Mongo game database provider should load friend helpers with their support slots, characters, equipment and memory gems, and nothing else")]
    public async Task Test38()
    {
        Given("two players, the first with a support slot, a character, a memory gem and stamina");
        await InsertPlayingAsync(_player with
        {
            SupportSlots = [new SupportPartySlotDataModel { Attribute = 4, CharacterId = "c00000003" }],
            Characters = [new CharacterDataModel { CharacterId = "c00000003", MasterCharacterId = 600100011101, Rarity = 3 }],
            MemoryGems = [new MemoryGemDataModel { MemoryGemId = "m00000001", MasterMemoryGemId = 61, CharacterId = "c00000003" }],
            MemoryGemSequence = 1,
            Stamina = new StaminaDataModel { Quantity = 12, LastUpdatedAt = Defaults.UtcNowUnixSeconds },
            RankLevel = 6,
            Region = "eu",
        });
        await InsertPlayingAsync(_player with { Number = 2, Name = "Quilto" });

        When("I load the helpers of players 2 and 1");
        var helpers = await _database.ListFriendHelpersAsync([2, 1]);

        Then("I expect both in number order with what a helper needs, and without items, points or tutorials");
        helpers.Select(player => player.Number).Should().Equal(1L, 2L);
        helpers[0].Name.Should().Be("Quilta");
        helpers[0].Gender.Should().Be(2);
        helpers[0].RankLevel.Should().Be(6);
        helpers[0].Region.Should().Be("eu");
        helpers[0].Stamina!.Quantity.Should().Be(12);
        helpers[0].SupportSlots!.Single().CharacterId.Should().Be("c00000003");
        helpers[0].Characters.Single().MasterCharacterId.Should().Be(600100011101);
        helpers[0].MemoryGems.Single().MemoryGemId.Should().Be("m00000001");
        helpers[0].MemoryGemSequence.Should().Be(1);
        helpers[0].Equipments.Single().EquipmentId.Should().Be("e00000001");
        helpers[0].EquipmentSequence.Should().Be(1);
        helpers.Should().OnlyContain(player => player.Items.Count == 0 && player.Points.Count == 0 && player.CompletedTutorialIds.Count == 0);
    }

    [Fact(DisplayName = "Mongo game database provider should leave players with no device account out of cards")]
    public async Task Test39()
    {
        Given("a playing player, one whose device left by Delete User Data, and one who never chose a name");
        await InsertLeftAndUnnamedPlayersAsync();

        When("I load all three cards");
        var cards = await _database.ListPlayerCardsAsync([1, 2, 3]);

        Then("I expect the cards of the two who still play");
        cards.Select(player => player.Number).Should().Equal(1L, 3L);
    }

    [Fact(DisplayName = "Mongo game database provider should leave players with no device account and unnamed ones out of suggestions near a rank")]
    public async Task Test40()
    {
        Given("a playing player, one whose device left by Delete User Data, and one who never chose a name");
        await InsertLeftAndUnnamedPlayersAsync();

        When("I ask for suggestions near rank 1");
        var near = await _database.ListSuggestedPlayerCardsAsync([], 1, 10);

        Then("I expect only the named one who still plays suggested");
        near.Select(player => player.Number).Should().Equal(1L);
    }

    [Fact(DisplayName = "Mongo game database provider should leave players with no device account and unnamed ones out of the highest ranked suggestions")]
    public async Task Test41()
    {
        Given("a playing player, one whose device left by Delete User Data, and one who never chose a name");
        await InsertLeftAndUnnamedPlayersAsync();

        When("I ask for suggestions without a rank");
        var top = await _database.ListSuggestedPlayerCardsAsync([], null, 10);

        Then("I expect only the named one who still plays suggested");
        top.Select(player => player.Number).Should().Equal(1L);
    }

    [Fact(DisplayName = "Mongo game database provider should delete every friendship and application of one player, and no others")]
    public async Task Test42()
    {
        Given("player 1 is friends with player 2, applied to player 3, has an application from player 4, and players 2 and 3 are friends");
        await _database.InsertFriendshipAsync(Friendship("one", 1, 2) with { ApprovedAt = Defaults.UtcNowUnixSeconds });
        await _database.InsertFriendshipAsync(Friendship("two", 1, 3));
        await _database.InsertFriendshipAsync(Friendship("three", 4, 1));
        await _database.InsertFriendshipAsync(Friendship("four", 2, 3) with { ApprovedAt = Defaults.UtcNowUnixSeconds });

        When("I delete player 1's friendships");
        await _database.DeleteFriendshipsOfAsync(1);

        Then("I expect player 1 to have none left, and players 2 and 3 still friends");
        (await _database.ListFriendshipsAsync(1)).Should().BeEmpty();
        (await _database.ListFriendshipsAsync(2)).Select(friendship => friendship.Id).Should().Equal("four");
    }

    [Fact(DisplayName = "Mongo game database provider should load only a player's region and helper uses for the helper picker")]
    public async Task Test43()
    {
        Given("a player in Europe who used player 2's helper");
        await InsertHelperUserAsync();

        When("I load the helper uses of that player");
        var known = await _database.GetHelperUsesAsync(1);

        Then("I expect the region and the one use, without the player's name, items or equipment");
        known!.Region.Should().Be("eu");
        known.HelperUses.Should().ContainSingle().Which.Should().Be(new HelperUseDataModel { Friend = 2, Count = 1, LastUsedAt = Defaults.UtcNowUnixSeconds });
        known.Name.Should().BeEmpty();
        (known.Items.Count, known.Equipments.Count).Should().Be((0, 0));
    }

    [Fact(DisplayName = "Mongo game database provider should load no helper uses for an unknown player")]
    public async Task Test44()
    {
        Given("a player in Europe who used player 2's helper");
        await InsertHelperUserAsync();

        When("I load the helper uses of player 9");
        var unknown = await _database.GetHelperUsesAsync(9);

        Then("I expect nothing for player 9");
        unknown.Should().BeNull();
    }

    [Fact(DisplayName = "Mongo game database provider should read a player stored before spend history as having no spends")]
    public async Task Test45()
    {
        Given("a player stored without a gem spends field");
        await _database.InsertPlayerIfAbsentAsync(_player);
        await PlayersCollection().UpdateOneAsync(
            new BsonDocument("_id", 1L),
            new BsonDocument("$unset", new BsonDocument("gemSpends", "")),
            cancellationToken: TestContext.Current.CancellationToken);

        When("I read the player");
        var stored = await _database.GetPlayerByNumberAsync(1);

        Then("I expect an empty spend history");
        stored!.GemSpends.Should().BeEmpty();
    }

    [Fact(DisplayName = "Mongo game database provider should store a player's gem spends and read them back")]
    public async Task Test46()
    {
        Given("a stored player");
        await _database.InsertPlayerIfAbsentAsync(_player);

        When("I save the player with two gem spends");
        await _database.UpdatePlayerAsync(_player with
        {
            GemSpends =
            [
                new GemSpendDataModel { Amount = 30, Purpose = "A stamina refill", SpentAt = Defaults.UtcNowUnixSeconds },
                new GemSpendDataModel { Amount = 300, Purpose = "A harvest", SpentAt = Defaults.UtcNowUnixSeconds - 60 },
            ],
        });

        Then("I expect both spends back, in order");
        var stored = await _database.GetPlayerByNumberAsync(1);
        stored!.GemSpends.Should().Equal(
            new GemSpendDataModel { Amount = 30, Purpose = "A stamina refill", SpentAt = Defaults.UtcNowUnixSeconds },
            new GemSpendDataModel { Amount = 300, Purpose = "A harvest", SpentAt = Defaults.UtcNowUnixSeconds - 60 });
    }

    [Fact(DisplayName = "Mongo game database provider should list the players one player invited, by number, with only their cleared chapters")]
    public async Task Test55()
    {
        Given("players 3 and 2 entered player 1's invite code, and player 4 entered player 9's");
        var chapters = new List<QuestChapterDataModel> { new() { MasterQuestChapterId = 210010001109, ClearCount = 1 } };
        await _database.InsertPlayerIfAbsentAsync(_player with { Number = 3, Name = "Three", InvitedBy = 1, QuestChapters = chapters });
        await _database.InsertPlayerIfAbsentAsync(_player with { Number = 2, Name = "Two", InvitedBy = 1 });
        await _database.InsertPlayerIfAbsentAsync(_player with { Number = 4, Name = "Four", InvitedBy = 9, QuestChapters = chapters });

        When("I list player 1's invitees");
        var invitees = await _database.ListInviteesAsync(1);

        Then("I expect players 2 and 3, with their chapters and without their names");
        invitees.Select(invitee => invitee.Number).Should().Equal(2, 3);
        invitees[1].QuestChapters.Should().ContainSingle().Which.Should().BeEquivalentTo(chapters[0]);
        invitees.Should().OnlyContain(invitee => invitee.Name.Length == 0);
    }

    private static DataTransferDataModel VerifiedTransfer() => new()
    {
        Number = 3,
        Code = "DCBAFEHGJKLM",
        IssuedAt = Defaults.UtcNowUnixSeconds,
        PasswordHash = "salt:hash",
        FailedTries = 1,
        Token = "token-1",
        TransferUuid = "11111111222233334444555555555555",
        VerifiedAt = Defaults.UtcNowUnixSeconds,
    };

    private async Task InsertThreeFriendshipsAsync()
    {
        await _database.InsertFriendshipAsync(Friendship("one", 1, 2));
        await _database.InsertFriendshipAsync(Friendship("two", 3, 1));
        await _database.InsertFriendshipAsync(Friendship("three", 2, 3));
    }

    private async Task InsertSuggestablePlayersAsync()
    {
        await InsertPlayingAsync(_player with { Number = 1, RankLevel = 0, MissionsSeenAt = null });
        await InsertPlayingAsync(_player with { Number = 2, Name = "Three", RankLevel = 3, MissionsSeenAt = SeenDaysAgo(1) });
        await InsertPlayingAsync(_player with { Number = 3, Name = "FiveOld", RankLevel = 5, MissionsSeenAt = SeenDaysAgo(9) });
        await InsertPlayingAsync(_player with { Number = 4, Name = "FiveNew", RankLevel = 5, MissionsSeenAt = SeenDaysAgo(2) });
        await InsertPlayingAsync(_player with { Number = 5, Name = "Nine", RankLevel = 9, MissionsSeenAt = SeenDaysAgo(0) });
    }

    private async Task InsertLeftAndUnnamedPlayersAsync()
    {
        await InsertPlayingAsync(_player);
        await _database.InsertPlayerIfAbsentAsync(_player with { Number = 2, Name = "Gone" });
        await InsertPlayingAsync(_player with { Number = 3, Name = string.Empty });
    }

    private Task InsertHelperUserAsync() =>
        _database.InsertPlayerIfAbsentAsync(_player with
        {
            Region = "eu",
            HelperUses = [new HelperUseDataModel { Friend = 2, Count = 1, LastUsedAt = Defaults.UtcNowUnixSeconds }],
        });

    private async Task InsertPlayingAsync(PlayerDataModel player)
    {
        await _database.InsertAccountAsync(_account with { Number = player.Number, Uuid = player.Number.ToString("x32", CultureInfo.InvariantCulture) });
        await _database.InsertPlayerIfAbsentAsync(player);
    }

    private static long SeenDaysAgo(int days) => Defaults.UtcNow.AddDays(-days).ToUnixTimeSeconds();

    private static FriendshipDataModel Friendship(string id, long applicant, long target) => new()
    {
        Id = id,
        Pair = $"{Math.Min(applicant, target)}:{Math.Max(applicant, target)}",
        Applicant = applicant,
        Target = target,
        AppliedAt = Defaults.RegisteredAtUnixSeconds,
    };

    [Theory(DisplayName = "Mongo game database provider should give back an account whose move stopped before the new row was written, when it is looked up ")]
    [InlineData("by its uuid")]
    [InlineData("by its number")]
    [InlineData("in the list of accounts")]
    public async Task Test70(string lookup)
    {
        Given("a move to number 9 that fails because that number is taken");
        await StopMoveHalfwayAsync();

        When("I look the account up");
        var account = await LookUpAsync(lookup);

        Then("I expect it as it was before the move");
        account.Should().BeEquivalentTo(_account);

        Then("I expect a new move to work");
        await _database.MoveAccountAsync(1, _account with { Number = 10 });
        (await _database.GetAccountByUuidAsync(_account.Uuid)).Should().BeEquivalentTo(_account with { Number = 10 });
        (await _database.GetAccountByNumberAsync(1)).Should().BeNull();
    }

    [Theory(DisplayName = "Mongo game database provider should give back an account whose move stopped before the old row was removed, when it is looked up ")]
    [InlineData("by its number", "moving-to-7")]
    [InlineData("in the list of accounts", "moving-to-7")]
    [InlineData("by its number", "moving-back-to-1")]
    public async Task Test71(string lookup, string oldRowUuid)
    {
        Given("an account moved to number 7, with the old row still there and no player with number 7");
        await _database.InsertAccountAsync(_account with { Number = 7 });
        await _database.InsertAccountAsync(_account with { Uuid = oldRowUuid, MovingUuid = _account.Uuid });

        When("I look the old number up");
        var account = await LookUpAsync(lookup);

        Then("I expect it as it was before the move, and number 7 gone");
        account.Should().BeEquivalentTo(_account);
        (await _database.GetAccountByUuidAsync(_account.Uuid)).Should().BeEquivalentTo(_account);
        (await _database.GetAccountByNumberAsync(7)).Should().BeNull();
        (await _database.CountAccountsAsync()).Should().Be(1);
    }

    [Fact(DisplayName = "Mongo game database provider should keep the new phone's uuid when an account is transferred after its move stopped halfway")]
    public async Task Test72()
    {
        Given("an account whose move stopped halfway");
        await StopMoveHalfwayAsync();

        When("I replace it with the new phone's uuid");
        var transferred = _account with { Uuid = "11111111222233334444555555555555", DeviceId = "new-phone" };
        await _database.ReplaceAccountAsync(transferred);

        Then("I expect the new uuid kept, and the old one unknown");
        (await _database.GetAccountByNumberAsync(1)).Should().BeEquivalentTo(transferred);
        (await _database.GetAccountByUuidAsync(_account.Uuid)).Should().BeNull();
    }

    [Theory(DisplayName = "Mongo game database provider should finish a move once the new number has a player, when the old number is looked up ")]
    [InlineData("by its number")]
    [InlineData("in the list of accounts")]
    public async Task Test73(string lookup)
    {
        Given("an account moved to number 7, with the old row still there and a player with number 7");
        await _database.InsertAccountAsync(_account with { Number = 7 });
        await _database.InsertAccountAsync(_account with { Uuid = "moving-to-7", MovingUuid = _account.Uuid });
        await _database.InsertPlayerIfAbsentAsync(_player with { Number = 7 });

        When("I look the old number up");
        var account = await LookUpAsync(lookup);

        Then("I expect nothing for it, and number 7 kept");
        account.Should().BeNull();
        (await _database.ListAccountsAsync()).Should().BeEquivalentTo([_account with { Number = 7 }]);
        (await _database.CountAccountsAsync()).Should().Be(1);
    }

    [Fact(DisplayName = "Mongo game database provider should never lose or double an account that is looked up while it moves")]
    public async Task Test74()
    {
        Given("100 accounts");
        var accounts = Enumerable.Range(1, 100).Select(number => _account with { Number = number, Uuid = $"{number:x32}" }).ToList();
        await Task.WhenAll(accounts.Select(_database.InsertAccountAsync));

        When("I move them all, and look them up by number at the same time");
        var moves = await Task.WhenAll(accounts.Select(async account =>
        {
            var move = MoveAsync(account);
            await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => TryAsync(() => _database.GetAccountByNumberAsync(account.Number))));

            return (account.Uuid, Number: await move ? account.Number + 1000 : account.Number);
        }));

        Then("I expect each account once, under its new number if the move went through and its old one if not");
        var stored = await _database.ListAccountsAsync();
        stored.Select(account => (account.Uuid, account.Number)).Should().BeEquivalentTo(moves);
        (await _database.CountAccountsAsync()).Should().Be(100);
    }

    private async Task<bool> MoveAsync(AccountDataModel account)
    {
        var result = DocumentSave.Conflict;
        await TryAsync(async () => result = await _database.MoveAccountAsync(account.Number, account with { Number = account.Number + 1000 }));

        return result == DocumentSave.Saved;
    }

    private static async Task TryAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (MongoWriteException exception) when (exception.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
        }
    }

    private async Task StopMoveHalfwayAsync()
    {
        await _database.InsertAccountAsync(_account);
        await _database.InsertAccountAsync(_account with { Number = 9, Uuid = "b2c3d4e5f60718293a4b5c6d7e8f90a1" });
        var move = () => _database.MoveAccountAsync(1, _account with { Number = 9 });
        await move.Should().ThrowAsync<MongoWriteException>();
    }

    private async Task<AccountDataModel?> LookUpAsync(string lookup) => lookup switch
    {
        "by its uuid" => await _database.GetAccountByUuidAsync(_account.Uuid),
        "by its number" => await _database.GetAccountByNumberAsync(1),
        _ => (await _database.ListAccountsAsync()).SingleOrDefault(account => account.Number == 1),
    };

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
