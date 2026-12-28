using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using MongoDB.Bson;
using MongoDB.Driver;
using static Gareth.Infrastructure.Tests.Common.TestCoopRooms;

namespace Gareth.Infrastructure.Tests.Providers.Database;

public sealed partial class MongoGameDatabaseProviderTests
{
    private const string TransferCode = "DCBAFEHGJKLM";

    [Fact(DisplayName = "Mongo game database provider should refuse to save a co-op room someone else saved first, and keep theirs")]
    public async Task Test63()
    {
        Given("a room that two guests loaded, and the first of them saved");
        await _database.InsertCoopRoomAsync(Room());
        await _database.SaveCoopRoomAsync(Room() with { Guests = [Guest(2, 1)] });

        When("the second one saves the room as they loaded it");
        var save = await _database.SaveCoopRoomAsync(Room() with { Guests = [Guest(3, 1)] });

        Then("I expect a conflict, and the first guest still in the room");
        save.Should().Be(DocumentSave.Conflict);
        (await _database.GetCoopRoomAsync(RoomId))!.Guests.Should().Equal(Guest(2, 1));
    }

    [Fact(DisplayName = "Mongo game database provider should save a co-op room stored before versions, read as version 0")]
    public async Task Test64()
    {
        Given("a stored room with no version");
        await _database.InsertCoopRoomAsync(Room());
        using var client = new MongoClient(_connectionString);
        await client.GetDatabase(MongoUrl.Create(_connectionString).DatabaseName)
            .GetCollection<BsonDocument>(MongoGameDatabaseProvider.CoopRoomsCollectionName)
            .UpdateOneAsync(new BsonDocument("_id", RoomId), new BsonDocument("$unset", new BsonDocument("version", "")), cancellationToken: TestContext.Current.CancellationToken);
        var room = await _database.GetCoopRoomAsync(RoomId);

        When("I save it as a playing one");
        var save = await _database.SaveCoopRoomAsync(room! with { Status = 2 });

        Then("I expect it saved as version 1");
        save.Should().Be(DocumentSave.Saved);
        (await _database.GetCoopRoomAsync(RoomId)).Should().BeEquivalentTo(Room(status: 2) with { Version = 1 });
    }

    [Fact(DisplayName = "Mongo game database provider should not bring back a co-op room that is gone")]
    public async Task Test65()
    {
        When("I save a room nobody stored");
        var save = await _database.SaveCoopRoomAsync(Room());

        Then("I expect a conflict, and no room");
        save.Should().Be(DocumentSave.Conflict);
        (await _database.GetCoopRoomAsync(RoomId)).Should().BeNull();
    }

    [Fact(DisplayName = "Mongo game database provider should not let a guest reopen a co-op room its host has closed meanwhile")]
    public async Task Test66()
    {
        Given("a guest loaded an open room, then its host opened another one, which closed it");
        await _database.InsertCoopRoomAsync(Room());
        await _database.CloseCoopRoomsHostedByAsync(Defaults.AccountNumber);

        When("the guest saves the room they loaded");
        var save = await _database.SaveCoopRoomAsync(Room() with { Guests = [Guest(2, 1)] });

        Then("I expect a conflict, and the room still closed");
        save.Should().Be(DocumentSave.Conflict);
        (await _database.GetCoopRoomAsync(RoomId))!.Status.Should().Be(3);
    }

    [Fact(DisplayName = "Mongo game database provider should refuse to save a data transfer someone else saved first, and keep theirs")]
    public async Task Test67()
    {
        Given("a stored transfer that two requests loaded, and the first of them counted a wrong password");
        await _database.SaveDataTransferAsync(new DataTransferDataModel { Number = 3, Code = TransferCode });
        var loaded = await _database.GetDataTransferByNumberAsync(3);
        await _database.SaveDataTransferAsync(loaded! with { FailedTries = 1 });

        When("the second one saves the transfer as it loaded it");
        var save = await _database.SaveDataTransferAsync(loaded! with { FailedTries = 0 });

        Then("I expect a conflict, and the wrong password still counted");
        save.Should().Be(DocumentSave.Conflict);
        (await _database.GetDataTransferByNumberAsync(3))!.FailedTries.Should().Be(1);
    }

    [Fact(DisplayName = "Mongo game database provider should not bring back a data transfer that was completed meanwhile")]
    public async Task Test68()
    {
        Given("a request loaded a transfer, then the transfer was completed and deleted");
        await _database.SaveDataTransferAsync(new DataTransferDataModel { Number = 3, Code = TransferCode });
        var loaded = await _database.GetDataTransferByNumberAsync(3);
        await _database.DeleteDataTransferAsync(3);

        When("the request saves it");
        var save = await _database.SaveDataTransferAsync(loaded!);

        Then("I expect a conflict, and no transfer");
        save.Should().Be(DocumentSave.Conflict);
        (await _database.GetDataTransferByNumberAsync(3)).Should().BeNull();
    }

    [Fact(DisplayName = "Mongo game database provider should refuse to save a game date someone else saved first, and keep theirs")]
    public async Task Test69()
    {
        Given("two operators loaded a server with no game date, and the first of them set one");
        await _database.SaveCalendarAsync(new CalendarDataModel { ShiftWeeks = 10 });

        When("the second one sets another");
        var save = await _database.SaveCalendarAsync(new CalendarDataModel { ShiftWeeks = 20 });

        Then("I expect a conflict, and the first date kept");
        save.Should().Be(DocumentSave.Conflict);
        (await _database.GetCalendarAsync())!.ShiftWeeks.Should().Be(10);
    }
}
