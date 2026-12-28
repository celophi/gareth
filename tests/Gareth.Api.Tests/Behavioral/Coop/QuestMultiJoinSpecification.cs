using Gareth.Api.Tests.TestModels.Coop;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestCoopRooms;

namespace Gareth.Api.Tests.Behavioral.Coop;

public class QuestMultiJoinSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly List<CoopRoomDataModel> _rooms = [Room(host: 2)];

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public QuestMultiJoinSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);
        _gameDatabaseProviderMock.SetUpCoopRooms(() => _rooms);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest multi join should add me to the room's guests in the first free seat and store it")]
    public async Task Test1()
    {
        Given("the room has a guest in seat 1");
        _rooms[0] = Room(host: 2) with { Guests = [Guest(3, 1)] };

        When("I join room 12345678");
        var response = await JoinAsync(RoomNumber);

        Then("I expect the room with me as the last guest, in seat 2, since the game takes its own user id from the last guest");
        var body = await response.ReadGameContentAsAsync<TestQuestMultiRoomResponseViewModel>();
        response.ShouldBeOk();
        body.Code.Should().Be(0);
        body.Room.QuestMultiRoomId.Should().Be(RoomId);
        body.Room.PhotonConfig.AppId.Should().Be(Defaults.PhotonAppId);
        body.Room.GuestUsers.Should().Equal(
            new TestQuestMultiRoomGuestUserViewModel { UserId = 1000003, Number = 1 },
            new TestQuestMultiRoomGuestUserViewModel { UserId = Defaults.UserId, Number = 2 });
        _rooms[0].Guests.Should().BeEquivalentTo([Guest(3, 1), Guest(Defaults.AccountNumber, 2)], options => options.WithStrictOrdering());
    }

    [Fact(DisplayName = "Quest multi join should refuse a room number nobody has")]
    public async Task Test2()
    {
        When("I join room 99999999");
        var response = await JoinAsync(99_999_999);

        Then("I expect the game's room not found code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopRoomNotFound", "No open co-op room has this number.", "No co-op room has the number 99999999.");
    }

    [Theory(DisplayName = "Quest multi join should refuse as not found a room that is ")]
    [InlineData("closed", 3, 0)]
    [InlineData("quiet for over a minute", 1, 61)]
    public async Task Test3(string _, int status, int quietSeconds)
    {
        Given("the room is closed, or its host has gone quiet");
        _rooms[0] = Room(host: 2, status: status, checkedInAt: Defaults.UtcNowUnixSeconds - quietSeconds);

        When("I join it");
        var response = await JoinAsync(RoomNumber);

        Then("I expect the game's room not found code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopRoomNotFound", "No open co-op room has this number.", $"Co-op room {RoomNumber} is closed or its host has gone quiet.");
    }

    [Fact(DisplayName = "Quest multi join should refuse a room whose battle has started")]
    public async Task Test4()
    {
        Given("the room is playing");
        _rooms[0] = Room(host: 2, status: 2);

        When("I join it");
        var response = await JoinAsync(RoomNumber);

        Then("I expect the game's not open code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopRoomNotOpen", "This co-op room has already started its battle.", $"Co-op room {RoomNumber} has started its battle.");
    }

    [Fact(DisplayName = "Quest multi join should refuse a player the host removed")]
    public async Task Test5()
    {
        Given("the host removed me");
        _rooms[0] = Room(host: 2) with { Kicked = [Defaults.AccountNumber] };

        When("I join it");
        var response = await JoinAsync(RoomNumber);

        Then("I expect the game's kicked code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopRoomKicked", "The host removed this player from the co-op room.", $"The host removed player 1 from co-op room {RoomNumber}.");
    }

    [Fact(DisplayName = "Quest multi join should refuse a full room")]
    public async Task Test6()
    {
        Given("the room has two guests and holds three");
        _rooms[0] = Room(host: 2) with { Guests = [Guest(3, 1), Guest(4, 2)] };

        When("I join it");
        var response = await JoinAsync(RoomNumber);

        Then("I expect the game's room full code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopRoomFull", "This co-op room is full.", $"Co-op room {RoomNumber} has 3 players already.");
    }

    [Fact(DisplayName = "Quest multi join should refuse a player who has not cleared the quest when the room asks for it")]
    public async Task Test7()
    {
        Given("the room is for players who cleared the quest, and I have not");
        _rooms[0] = Room(host: 2) with { IsCleared = true };

        When("I join it");
        var response = await JoinAsync(RoomNumber);

        Then("I expect the game's not cleared code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopRoomNeedsClear",
            "This co-op room is only for players who have cleared its quest.",
            $"Co-op room {RoomNumber} is for players who have cleared chapter {ChapterId}.");
    }

    [Fact(DisplayName = "Quest multi join should let in a player who has cleared the quest when the room asks for it")]
    public async Task Test8()
    {
        Given("the room is for players who cleared the quest, and I have");
        _rooms[0] = Room(host: 2) with { IsCleared = true };
        _player = _player with { QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1 }] };

        When("I join it");
        var response = await JoinAsync(RoomNumber);

        Then("I expect the room");
        (await response.ReadGameContentAsAsync<TestQuestMultiRoomResponseViewModel>()).Room.Number.Should().Be(RoomNumber);
    }

    [Fact(DisplayName = "Quest multi join should let a guest back into a full playing room they are already in")]
    public async Task Test9()
    {
        Given("the room is full and playing, and I am one of its guests");
        _rooms[0] = Room(host: 2, status: 2) with { Guests = [Guest(Defaults.AccountNumber, 1), Guest(4, 2)] };

        When("I join it again");
        var response = await JoinAsync(RoomNumber);

        Then("I expect the room with me moved to the end, keeping my seat");
        (await response.ReadGameContentAsAsync<TestQuestMultiRoomResponseViewModel>()).Room.GuestUsers.Should().Equal(
            new TestQuestMultiRoomGuestUserViewModel { UserId = 1000004, Number = 2 },
            new TestQuestMultiRoomGuestUserViewModel { UserId = Defaults.UserId, Number = 1 });
    }

    [Fact(DisplayName = "Quest multi join should look at the room again when someone else joined at the same moment")]
    public async Task Test10()
    {
        Given("another guest is saved in the room between my loading and saving it");
        _gameDatabaseProviderMock
            .SetupSequence(a => a.GetCoopRoomByNumberAsync(RoomNumber))
            .ReturnsAsync(Room(host: 2))
            .ReturnsAsync(Room(host: 2) with { Guests = [Guest(3, 1)], Version = 1 });
        _rooms[0] = Room(host: 2) with { Guests = [Guest(3, 1)], Version = 1 };

        When("I join the room");
        var response = await JoinAsync(RoomNumber);

        Then("I expect us both in the room, in our own seats");
        (await response.ReadGameContentAsAsync<TestQuestMultiRoomResponseViewModel>()).Room.GuestUsers.Should().Equal(
            new TestQuestMultiRoomGuestUserViewModel { UserId = 1000003, Number = 1 },
            new TestQuestMultiRoomGuestUserViewModel { UserId = Defaults.UserId, Number = 2 });
        _rooms[0].Guests.Should().Equal(Guest(3, 1), Guest(Defaults.AccountNumber, 2));
    }

    #region Helpers

    private Task<HttpResponseMessage> JoinAsync(int number) =>
        _httpClient.PostGameAsync("/api/quest/multi/join", Request(("number", number)), Defaults.PlayerId);

    #endregion
}
