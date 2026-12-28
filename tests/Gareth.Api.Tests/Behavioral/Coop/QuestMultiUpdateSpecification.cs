using System.Text.Json.Nodes;
using Gareth.Api.Tests.TestModels.Coop;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestCoopRooms;

namespace Gareth.Api.Tests.Behavioral.Coop;

public class QuestMultiUpdateSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long Earlier = Defaults.UtcNowUnixSeconds - 10;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly List<CoopRoomDataModel> _rooms = [Room(checkedInAt: Earlier)];

    private JsonObject _room = SentRoom(1);

    public QuestMultiUpdateSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.SetUpCoopRooms(() => _rooms);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest multi update should store the host's room as sent, checked in now")]
    public async Task Test1()
    {
        When("I, the host, send my room with a guest, a kicked player and new settings");
        var response = await UpdateAsync();

        Then("I expect the room returned as stored");
        var room = (await response.ReadGameContentAsAsync<TestQuestMultiRoomResponseViewModel>()).Room;
        response.ShouldBeOk();
        room.Message.Should().Be("Two more please");
        room.GuestUsers.Should().Equal(new TestQuestMultiRoomGuestUserViewModel { UserId = 1_000_002, Number = 1 });

        Then("I expect the room stored with the sent settings, guests, kicks and host card, and checked in now");
        _rooms.Should().ContainSingle().Which.Should().BeEquivalentTo(Room(checkedInAt: Defaults.UtcNowUnixSeconds) with
        {
            OpenedAt = Earlier - 30,
            NeedsNumber = true,
            MinCharacterLevel = 40,
            IsCleared = false,
            CanAutoPlay = true,
            Message = "Two more please",
            Host = new CoopRoomHostDataModel
            {
                Number = Defaults.AccountNumber,
                Name = "Quilta",
                Level = 13,
                MasterUserTitleId = 15001010003,
                MasterCharacterId = 600211101002,
                CharacterLevel = 31,
                CharacterRarity = 5,
            },
            Guests = [Guest(2, 1)],
            Kicked = [3],
            Version = 1,
        });
    }

    [Fact(DisplayName = "Quest multi update should note when the room's battle first starts")]
    public async Task Test2()
    {
        Given("I send the room as playing");
        _room = SentRoom(2);

        When("I update the room");
        await UpdateAsync();

        Then("I expect the room playing since now");
        _rooms[0].Status.Should().Be(2);
        _rooms[0].PlayedAt.Should().Be(Defaults.UtcNowUnixSeconds);
    }

    [Fact(DisplayName = "Quest multi update should close the room when the host leaves")]
    public async Task Test3()
    {
        Given("I send the room as closed");
        _room = SentRoom(3);

        When("I update the room");
        var response = await UpdateAsync();

        Then("I expect the room closed");
        (await response.ReadGameContentAsAsync<TestQuestMultiRoomResponseViewModel>()).Room.Status.Should().Be(3);
        _rooms[0].Status.Should().Be(3);
    }

    [Fact(DisplayName = "Quest multi update should keep a closed room closed and unchanged")]
    public async Task Test4()
    {
        Given("the room is closed");
        _rooms[0] = Room(status: 3, checkedInAt: Earlier);

        When("I send it as open");
        var response = await UpdateAsync();

        Then("I expect the closed room back and nothing stored");
        (await response.ReadGameContentAsAsync<TestQuestMultiRoomResponseViewModel>()).Room.Status.Should().Be(3);
        _gameDatabaseProviderMock.Verify(a => a.SaveCoopRoomAsync(It.IsAny<CoopRoomDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Quest multi update should keep the room's status when the sent status is not one the game uses")]
    public async Task Test5()
    {
        Given("I send status 9");
        _room = SentRoom(9);

        When("I update the room");
        await UpdateAsync();

        Then("I expect the room still open");
        _rooms[0].Status.Should().Be(1);
    }

    [Fact(DisplayName = "Quest multi update should drop the host, repeats and players past the room's size from the guests")]
    public async Task Test6()
    {
        Given("I send myself, a repeat and a third guest among the guests");
        _room["guestUsers"] = new JsonArray(
            Seat(Defaults.UserId, 0), Seat(1_000_002, 1), Seat(1_000_002, 1), Seat(1_000_003, 2), Seat(1_000_004, 3), Seat(-5, 4), null);
        _room["kickUserIds"] = new JsonArray(Defaults.UserId, 1_000_005, 1_000_005, -1);

        When("I update the room");
        await UpdateAsync();

        Then("I expect the first two other players as guests and the kicked player once");
        _rooms[0].Guests.Should().Equal(Guest(2, 1), Guest(3, 2));
        _rooms[0].Kicked.Should().Equal(5);
    }

    [Fact(DisplayName = "Quest multi update should refuse a player who is not the host")]
    public async Task Test7()
    {
        Given("the room is hosted by someone else");
        _rooms[0] = Room(host: 2, checkedInAt: Earlier);

        When("I update the room");
        var response = await UpdateAsync();

        Then("I expect the game's update code and nothing stored");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopRoomNotHost", "Only the host can change a co-op room.", $"Player 1 is not the host of co-op room {RoomNumber}.");
        _gameDatabaseProviderMock.Verify(a => a.SaveCoopRoomAsync(It.IsAny<CoopRoomDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Quest multi update should refuse as gone a room id that is ")]
    [InlineData("unknown", "room-2")]
    [InlineData("blank", "")]
    public async Task Test8(string _, string roomId)
    {
        Given("I send a room id no room has");
        _room["questMultiRoomId"] = roomId;

        When("I update the room");
        var response = await UpdateAsync();

        Then("I expect the game's room gone code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopRoomGone", "This co-op room no longer exists.", $"No co-op room has the id {roomId}.");
    }

    [Fact(DisplayName = "Quest multi update should refuse an update with no room")]
    public async Task Test9()
    {
        When("I send an update with no room");
        var response = await _httpClient.PostGameAsync("/api/quest/multi/update", Request(), Defaults.PlayerId);

        Then("I expect the game's room gone code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopRoomGone", "This co-op room no longer exists.", "The update names no co-op room.");
    }

    [Fact(DisplayName = "Quest multi update should make a guest the host when it sends the room as its own after the host leaves")]
    public async Task Test10()
    {
        Given("I am the only guest in a room hosted by player 2, and I send the room with myself as host and no guests");
        _rooms[0] = Room(host: 2, checkedInAt: Earlier) with { Guests = [Guest(Defaults.AccountNumber, 1)] };
        _room["hostUser"]!["userId"] = Defaults.UserId;
        _room["guestUsers"] = new JsonArray();

        When("I update the room");
        var response = await UpdateAsync();

        Then("I expect the room stored with me as its host and no guests");
        response.ShouldBeOk();
        _rooms[0].Host.Number.Should().Be(Defaults.AccountNumber);
        _rooms[0].Guests.Should().BeEmpty();
    }

    #region Helpers

    private static JsonObject SentRoom(int status) => new()
    {
        ["questMultiRoomId"] = RoomId,
        ["number"] = RoomNumber,
        ["masterQuestChapterId"] = ChapterId,
        ["status"] = status,
        ["needsNumber"] = true,
        ["minCharacterLevel"] = 40,
        ["isCleared"] = false,
        ["canAutoPlay"] = true,
        ["message"] = "Two more please",
        ["hostUser"] = new JsonObject
        {
            ["userId"] = 1_000_009,
            ["userName"] = "Quilta",
            ["userLevel"] = 13,
            ["masterUserTitleId"] = 15001010003,
            ["masterCharacterId"] = 600211101002,
            ["characterLevel"] = 31,
            ["characterRarity"] = 5,
        },
        ["guestUsers"] = new JsonArray(Seat(1_000_002, 1)),
        ["kickUserIds"] = new JsonArray(1_000_003),
        ["photonRoomName"] = PhotonRoomName,
    };

    private static JsonObject Seat(long userId, int number) => new() { ["userId"] = userId, ["number"] = number };

    private Task<HttpResponseMessage> UpdateAsync() =>
        _httpClient.PostGameAsync("/api/quest/multi/update", Request(("room", _room)), Defaults.PlayerId);

    #endregion
}
