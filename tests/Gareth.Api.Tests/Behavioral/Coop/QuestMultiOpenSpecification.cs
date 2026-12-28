using Gareth.Api.Tests.TestModels.Coop;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestCoopRooms;

namespace Gareth.Api.Tests.Behavioral.Coop;

public class QuestMultiOpenSpecification : IClassFixture<WebApplicationFactoryFixture>, IClassFixture<CoopOffWebApplicationFactoryFixture>
{
    private const string LeaderId = "leader";
    private const long LeaderMasterCharacterId = 600211101001;
    private const long TitleId = 15001010002;

    private static readonly Guid NewId = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7");

    private readonly HttpClient _httpClient;
    private readonly HttpClient _coopOffHttpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IRandomProvider> _randomProviderMock;

    private readonly List<CoopRoomDataModel> _rooms = [];

    private QuestChapterMasterInfo _chapter = new(ChapterId, 210038001, 0, 0, 0, 0, 0, 0, 0, 0) { CanMultiplay = true, MultiPlayerCount = 3 };

    private string _photonRoomName = PhotonRoomName;

    public QuestMultiOpenSpecification(WebApplicationFactoryFixture webApplicationFactory, CoopOffWebApplicationFactoryFixture coopOffWebApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => new PlayerDataModel
        {
            Number = Defaults.AccountNumber,
            Name = "Quilta",
            RankLevel = 12,
            RegisteredAt = Defaults.RegisteredAtUnixSeconds,
            Characters = [new CharacterDataModel { CharacterId = LeaderId, MasterCharacterId = LeaderMasterCharacterId, Rarity = 4, Level = 30 }],
            MultiParties =
            [
                new MultiPartyDataModel
                {
                    PartyId = 1,
                    Slots = [new MultiPartySlotDataModel(), new MultiPartySlotDataModel { CharacterId = LeaderId }, new MultiPartySlotDataModel()],
                    MasterUserTitleId = TitleId,
                },
            ],
        });
        _gameDatabaseProviderMock.SetUpCoopRooms(() => _rooms);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.Setup(a => a.GetQuestChapter(It.IsAny<long>())).Returns(() => _chapter);

        _randomProviderMock = webApplicationFactory.Mock<IRandomProvider>();
        _randomProviderMock.Setup(a => a.NextInt(It.IsAny<int>())).Returns(0);

        webApplicationFactory.Mock<IGuidProvider>().Setup(a => a.NewGuid()).Returns(NewId);

        _httpClient = webApplicationFactory.CreateClient();

        coopOffWebApplicationFactory.MockSignedRequests();
        _coopOffHttpClient = coopOffWebApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest multi open should store a new open room hosted by the player and return it with the server's Photon app id")]
    public async Task Test1()
    {
        When("I open a room for the chapter");
        var response = await OpenAsync(_httpClient);

        Then("I expect the room with the lowest room number, my multi party leader as host, and the Photon app id");
        await response.ShouldBeOkWithGameResponseAsync(new TestQuestMultiRoomResponseViewModel
        {
            Code = 0,
            Room = new TestQuestMultiRoomViewModel
            {
                QuestMultiRoomId = NewId.ToString("N"),
                Number = 10_000_000,
                MasterQuestChapterId = ChapterId,
                Status = 1,
                NeedsNumber = false,
                MinCharacterLevel = 20,
                IsCleared = true,
                CanAutoPlay = true,
                Message = "Let's go",
                ApplicationVersion = "1.13.1",
                AssetHash = string.Empty,
                HostUser = new TestQuestMultiRoomHostUserViewModel
                {
                    UserId = Defaults.UserId,
                    UserName = "Quilta",
                    UserLevel = 12,
                    MasterUserTitleId = TitleId,
                    MasterCharacterId = LeaderMasterCharacterId,
                    CharacterLevel = 30,
                    CharacterRarity = 4,
                },
                GuestUsers = [],
                KickUserIds = [],
                MaxUserCount = 3,
                PhotonConfig = new TestPhotonConfigViewModel { AppId = Defaults.PhotonAppId, Server = string.Empty, IsCloud = true, IsServer = false },
                PhotonRoomName = PhotonRoomName,
                StartHostUser = null,
                OpenedAt = Defaults.UtcNowUnixSeconds,
                PlayedAt = 0,
            },
        });

        Then("I expect the room stored");
        _rooms.Should().ContainSingle().Which.Should().BeEquivalentTo(new CoopRoomDataModel
        {
            Id = NewId.ToString("N"),
            Number = 10_000_000,
            MasterQuestChapterId = ChapterId,
            Status = 1,
            MinCharacterLevel = 20,
            IsCleared = true,
            CanAutoPlay = true,
            Message = "Let's go",
            Host = new CoopRoomHostDataModel
            {
                Number = Defaults.AccountNumber,
                Name = "Quilta",
                Level = 12,
                MasterUserTitleId = TitleId,
                MasterCharacterId = LeaderMasterCharacterId,
                CharacterLevel = 30,
                CharacterRarity = 4,
            },
            MaxUserCount = 3,
            PhotonRoomName = PhotonRoomName,
            ApplicationVersion = "1.13.1",
            OpenedAt = Defaults.UtcNowUnixSeconds,
            CheckedInAt = Defaults.UtcNowUnixSeconds,
        });
    }

    [Fact(DisplayName = "Quest multi open should close the player's earlier rooms and delete rooms quiet for a day before opening")]
    public async Task Test2()
    {
        When("I open a room");
        await OpenAsync(_httpClient);

        Then("I expect my earlier rooms closed and day old rooms deleted");
        _gameDatabaseProviderMock.Verify(a => a.CloseCoopRoomsHostedByAsync(Defaults.AccountNumber), Times.Once());
        _gameDatabaseProviderMock.Verify(a => a.DeleteCoopRoomsCheckedInBeforeAsync(Defaults.UtcNowUnixSeconds - 86_400), Times.Once());
    }

    [Fact(DisplayName = "Quest multi open should pick another room number when the first one is taken")]
    public async Task Test3()
    {
        Given("room number 10000000 is taken, and the second draw gives 10000007");
        _rooms.Add(Room(host: 9, id: "other", number: 10_000_000));
        _randomProviderMock.SetupSequence(a => a.NextInt(It.IsAny<int>())).Returns(0).Returns(7);

        When("I open a room");
        var response = await OpenAsync(_httpClient);

        Then("I expect the room to get the free number");
        (await response.ReadGameContentAsAsync<TestQuestMultiRoomResponseViewModel>()).Room.Number.Should().Be(10_000_007);
        _rooms.Should().HaveCount(2);
    }

    [Fact(DisplayName = "Quest multi open should refuse when no free room number turns up in ten tries")]
    public async Task Test4()
    {
        Given("room number 10000000 is taken and every draw gives it");
        _rooms.Add(Room(host: 9, id: "other", number: 10_000_000));

        When("I open a room");
        var response = await OpenAsync(_httpClient);

        Then("I expect the game's can not open code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopUnavailable", "Co-op is off on this server, or this quest can't be played in co-op.", "No free room number was found in 10 tries.");
    }

    [Fact(DisplayName = "Quest multi open should refuse a chapter that can't be played in co-op")]
    public async Task Test5()
    {
        Given("the chapter is solo only");
        _chapter = _chapter with { CanMultiplay = false };

        When("I open a room");
        var response = await OpenAsync(_httpClient);

        Then("I expect the game's can not open code and no room stored");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopUnavailable", "Co-op is off on this server, or this quest can't be played in co-op.", $"Chapter {ChapterId} can't be played in co-op.");
        _rooms.Should().BeEmpty();
    }

    [Theory(DisplayName = "Quest multi open should refuse a room with no Photon room name, sent as ")]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Test6(string photonRoomName)
    {
        Given("the game sends a blank Photon room name");
        _photonRoomName = photonRoomName;

        When("I open a room");
        var response = await OpenAsync(_httpClient);

        Then("I expect the game's can not open code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopUnavailable", "Co-op is off on this server, or this quest can't be played in co-op.", "A co-op room needs the Photon room name the game chose.");
    }

    [Fact(DisplayName = "Quest multi open should refuse when the server has no Photon app id")]
    public async Task Test7()
    {
        When("I open a room on a server with co-op off");
        var response = await OpenAsync(_coopOffHttpClient);

        Then("I expect the game's can not open code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopUnavailable", "Co-op is off on this server, or this quest can't be played in co-op.", "Co-op is off: set Coop:PhotonAppId to turn it on.");
    }

    #region Helpers

    private Task<HttpResponseMessage> OpenAsync(HttpClient httpClient) => httpClient.PostGameAsync(
        "/api/quest/multi/open",
        Request(
            ("masterQuestChapterId", ChapterId),
            ("needsNumber", false),
            ("minCharacterLevel", 20),
            ("isCleared", true),
            ("canAutoPlay", true),
            ("message", "Let's go"),
            ("photonRoomName", _photonRoomName)),
        Defaults.PlayerId);

    #endregion
}
