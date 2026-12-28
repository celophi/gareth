using Gareth.Api.Tests.TestModels.Coop;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestCoopRooms;

namespace Gareth.Api.Tests.Behavioral.Coop;

public class QuestMultiGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly List<CoopRoomDataModel> _rooms = [];

    public QuestMultiGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.SetUpCoopRooms(() => _rooms);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest multi gets should list the open rooms of the chapter that the player may join, newest check in first")]
    public async Task Test1()
    {
        Given("two rooms the player may join, and rooms they may not");
        _rooms.AddRange(
        [
            Room(host: 2, id: "older", number: 200_000, checkedInAt: Defaults.UtcNowUnixSeconds - 20),
            Room(host: 3, id: "newer", number: 300_000, checkedInAt: Defaults.UtcNowUnixSeconds - 5),
            Room(host: Defaults.AccountNumber, id: "mine", number: 400_000),
            Room(host: 4, id: "private", number: 500_000) with { NeedsNumber = true },
            Room(host: 5, id: "full", number: 600_000) with { Guests = [Guest(6, 1), Guest(7, 2)] },
            Room(host: 6, id: "kicked", number: 700_000) with { Kicked = [Defaults.AccountNumber] },
            Room(host: 7, id: "playing", number: 800_000, status: 2),
            Room(host: 8, id: "closed", number: 900_000, status: 3),
            Room(host: 9, id: "quiet", number: 910_000, checkedInAt: Defaults.UtcNowUnixSeconds - 61),
            Room(host: 10, id: "other chapter", number: 920_000) with { MasterQuestChapterId = ChapterId + 1 },
        ]);

        When("I ask for the chapter's rooms");
        var response = await GetsAsync();

        Then("I expect the two joinable rooms, newest first");
        var body = await response.ReadGameContentAsAsync<TestQuestMultiGetsResponseViewModel>();
        response.ShouldBeOk();
        body.Code.Should().Be(0);
        body.Rooms.Select(room => room.QuestMultiRoomId).Should().Equal("newer", "older");
    }

    [Fact(DisplayName = "Quest multi gets should send the room's Photon app id and host with each room")]
    public async Task Test2()
    {
        Given("one joinable room");
        _rooms.Add(Room(host: 2) with { Guests = [Guest(3, 1)], Kicked = [4] });

        When("I ask for the chapter's rooms");
        var response = await GetsAsync();

        Then("I expect the room with the host, the guest, the kicked player and the Photon app id");
        var room = (await response.ReadGameContentAsAsync<TestQuestMultiGetsResponseViewModel>()).Rooms.Should().ContainSingle().Subject;
        room.HostUser.Should().Be(new TestQuestMultiRoomHostUserViewModel
        {
            UserId = 1_000_002,
            UserName = "Host 2",
            UserLevel = 12,
            MasterUserTitleId = 15001010002,
            MasterCharacterId = 600211101001,
            CharacterLevel = 30,
            CharacterRarity = 4,
        });
        room.GuestUsers.Should().Equal(new TestQuestMultiRoomGuestUserViewModel { UserId = 1_000_003, Number = 1 });
        room.KickUserIds.Should().Equal(1_000_004);
        room.PhotonConfig.Should().Be(new TestPhotonConfigViewModel
        {
            AppId = Defaults.PhotonAppId,
            Server = string.Empty,
            IsCloud = true,
            IsServer = false,
        });
        room.PhotonRoomName.Should().Be(PhotonRoomName);
    }

    [Fact(DisplayName = "Quest multi gets should only ask the database for rooms checked in within the last minute")]
    public async Task Test3()
    {
        When("I ask for the chapter's rooms");
        await GetsAsync();

        Then("I expect the database asked for open rooms of the chapter since a minute ago");
        _gameDatabaseProviderMock.Verify(a => a.ListOpenCoopRoomsAsync(ChapterId, Defaults.UtcNowUnixSeconds - 60, 50), Times.Once());
    }

    [Fact(DisplayName = "Quest multi gets should list the open rooms of every quest when the game sends chapter 0, as its room list does")]
    public async Task Test4()
    {
        Given("open rooms for two quests");
        _rooms.AddRange(
        [
            Room(host: 2, id: "this", number: 200_000, checkedInAt: Defaults.UtcNowUnixSeconds - 5),
            Room(host: 3, id: "other", number: 300_000) with { MasterQuestChapterId = ChapterId + 1 },
        ]);

        When("I ask for the rooms of chapter 0");
        var response = await GetsAsync(0);

        Then("I expect both rooms, newest first");
        (await response.ReadGameContentAsAsync<TestQuestMultiGetsResponseViewModel>()).Rooms.Select(room => room.QuestMultiRoomId)
            .Should().Equal("other", "this");
        _gameDatabaseProviderMock.Verify(a => a.ListOpenCoopRoomsAsync(null, Defaults.UtcNowUnixSeconds - 60, 50), Times.Once());
    }

    #region Helpers

    private Task<HttpResponseMessage> GetsAsync(long chapterId = ChapterId) =>
        _httpClient.PostGameAsync("/api/quest/multi/gets", Request(("masterQuestChapterId", chapterId)), Defaults.PlayerId);

    #endregion
}
