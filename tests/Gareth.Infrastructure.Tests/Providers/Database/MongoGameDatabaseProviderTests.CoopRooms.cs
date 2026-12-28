using static Gareth.Infrastructure.Tests.Common.TestCoopRooms;

namespace Gareth.Infrastructure.Tests.Providers.Database;

public sealed partial class MongoGameDatabaseProviderTests
{
    [Fact(DisplayName = "Mongo game database provider should store a co-op room and read it back by id and by number")]
    public async Task Test47()
    {
        Given("a room with a guest, a kick and a start time");
        var room = Room() with { Guests = [Guest(2, 1)], Kicked = [3], PlayedAt = Defaults.UtcNowUnixSeconds, StartHostUser = "host" };

        When("I store it");
        var stored = await _database.InsertCoopRoomAsync(room);

        Then("I expect it stored, and the same room back by id and by number");
        stored.Should().BeTrue();
        (await _database.GetCoopRoomAsync(RoomId)).Should().BeEquivalentTo(room);
        (await _database.GetCoopRoomByNumberAsync(RoomNumber)).Should().BeEquivalentTo(room);
    }

    [Fact(DisplayName = "Mongo game database provider should refuse a second co-op room with a number already in use")]
    public async Task Test48()
    {
        Given("a stored room");
        await _database.InsertCoopRoomAsync(Room());

        When("I store another room with the same number");
        var stored = await _database.InsertCoopRoomAsync(Room(host: 2, id: "room-2"));

        Then("I expect it refused, and the first room kept");
        stored.Should().BeFalse();
        (await _database.GetCoopRoomAsync("room-2")).Should().BeNull();
    }

    [Fact(DisplayName = "Mongo game database provider should find no co-op room for an unknown id or number")]
    public async Task Test49()
    {
        When("I look for a room nobody stored");
        var byId = await _database.GetCoopRoomAsync("nowhere");

        Then("I expect none by id or number");
        byId.Should().BeNull();
        (await _database.GetCoopRoomByNumberAsync(99_999_999)).Should().BeNull();
    }

    [Fact(DisplayName = "Mongo game database provider should list the open co-op rooms of a chapter checked in since a time, newest first, up to a limit")]
    public async Task Test50()
    {
        Given("open rooms checked in at different times, and rooms of another status or chapter");
        await _database.InsertCoopRoomAsync(Room(id: "old", number: 10_000_001, checkedInAt: Defaults.UtcNowUnixSeconds - 50));
        await _database.InsertCoopRoomAsync(Room(id: "new", number: 10_000_002, checkedInAt: Defaults.UtcNowUnixSeconds - 5));
        await _database.InsertCoopRoomAsync(Room(id: "middle", number: 10_000_003, checkedInAt: Defaults.UtcNowUnixSeconds - 20));
        await _database.InsertCoopRoomAsync(Room(id: "quiet", number: 10_000_004, checkedInAt: Defaults.UtcNowUnixSeconds - 61));
        await _database.InsertCoopRoomAsync(Room(id: "playing", number: 10_000_005, status: 2));
        await _database.InsertCoopRoomAsync(Room(id: "elsewhere", number: 10_000_006) with { MasterQuestChapterId = ChapterId + 1 });

        When("I list two rooms checked in within the last minute");
        var rooms = await _database.ListOpenCoopRoomsAsync(ChapterId, Defaults.UtcNowUnixSeconds - 60, 2);

        Then("I expect the two newest open rooms of the chapter");
        rooms.Select(room => room.Id).Should().Equal("new", "middle");
    }

    [Fact(DisplayName = "Mongo game database provider should list the open co-op rooms of every chapter when no chapter is given")]
    public async Task Test54()
    {
        Given("open rooms of two chapters, and a closed room");
        await _database.InsertCoopRoomAsync(Room(id: "this", number: 10_000_001, checkedInAt: Defaults.UtcNowUnixSeconds - 5));
        await _database.InsertCoopRoomAsync(Room(id: "other", number: 10_000_002) with { MasterQuestChapterId = ChapterId + 1 });
        await _database.InsertCoopRoomAsync(Room(id: "closed", number: 10_000_003, status: 3));

        When("I list rooms with no chapter");
        var rooms = await _database.ListOpenCoopRoomsAsync(null, Defaults.UtcNowUnixSeconds - 60, 50);

        Then("I expect both open rooms, newest first");
        rooms.Select(room => room.Id).Should().Equal("other", "this");
    }

    [Fact(DisplayName = "Mongo game database provider should save a stored co-op room")]
    public async Task Test51()
    {
        Given("a stored room");
        await _database.InsertCoopRoomAsync(Room());

        When("I save it as a playing one");
        await _database.SaveCoopRoomAsync(Room(status: 2) with { Guests = [Guest(2, 1)] });

        Then("I expect the playing room back");
        var stored = await _database.GetCoopRoomAsync(RoomId);
        stored!.Status.Should().Be(2);
        stored.Guests.Should().Equal(Guest(2, 1));
    }

    [Fact(DisplayName = "Mongo game database provider should close every co-op room a player hosts, and no others")]
    public async Task Test52()
    {
        Given("two rooms I host and one Riesz hosts");
        await _database.InsertCoopRoomAsync(Room(id: "mine", number: 10_000_001));
        await _database.InsertCoopRoomAsync(Room(id: "mine too", number: 10_000_002, status: 2));
        await _database.InsertCoopRoomAsync(Room(host: 2, id: "riesz", number: 10_000_003));

        When("I close my rooms");
        await _database.CloseCoopRoomsHostedByAsync(Defaults.AccountNumber);

        Then("I expect mine closed and Riesz's open");
        (await _database.GetCoopRoomAsync("mine"))!.Status.Should().Be(3);
        (await _database.GetCoopRoomAsync("mine too"))!.Status.Should().Be(3);
        (await _database.GetCoopRoomAsync("riesz"))!.Status.Should().Be(1);
    }

    [Fact(DisplayName = "Mongo game database provider should delete the co-op rooms checked in before a time")]
    public async Task Test53()
    {
        Given("a room checked in two days ago and one checked in now");
        await _database.InsertCoopRoomAsync(Room(id: "old", number: 10_000_001, checkedInAt: Defaults.UtcNowUnixSeconds - 172_800));
        await _database.InsertCoopRoomAsync(Room(id: "new", number: 10_000_002));

        When("I delete rooms checked in before a day ago");
        await _database.DeleteCoopRoomsCheckedInBeforeAsync(Defaults.UtcNowUnixSeconds - 86_400);

        Then("I expect only the new room left");
        (await _database.GetCoopRoomAsync("old")).Should().BeNull();
        (await _database.GetCoopRoomAsync("new")).Should().NotBeNull();
    }
}
