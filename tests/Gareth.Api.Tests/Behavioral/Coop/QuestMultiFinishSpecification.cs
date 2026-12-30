using System.Text.Json.Nodes;
using Gareth.Api.Tests.TestModels.Coop;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestCoopRooms;
using static Gareth.Api.Tests.Common.TestFriends;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Coop;

public class QuestMultiFinishSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long FirstMasterCharacterId = 600211101001;
    private const long SecondMasterCharacterId = 600212101001;
    private const long DuranLeaderMasterCharacterId = 600213101001;
    private const long ClearRewardGroupId = 500;
    private const long FirstClearRewardGroupId = 600;
    private const long ClearRewardId = 5001;
    private const long FirstClearRewardId = 6001;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private readonly List<FriendshipDataModel> _friendships = Friendships();
    private readonly List<CoopRoomDataModel> _rooms = [Room(host: Riesz, status: 2) with { Guests = [Guest(Defaults.AccountNumber, 1), Guest(Duran, 2)] }];

    private bool _isCleared = true;

    public QuestMultiFinishSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _players[0] = _players[0] with
        {
            Characters =
            [
                new CharacterDataModel { CharacterId = "first", MasterCharacterId = FirstMasterCharacterId, Rarity = 4, Level = 1 },
                new CharacterDataModel { CharacterId = "second", MasterCharacterId = SecondMasterCharacterId, Rarity = 3, Level = 1 },
            ],
            MultiParties =
            [
                new MultiPartyDataModel
                {
                    PartyId = 1,
                    Slots = [new MultiPartySlotDataModel { CharacterId = "first" }, new MultiPartySlotDataModel(), new MultiPartySlotDataModel { CharacterId = "second" }],
                },
            ],
            QuestBattle = new QuestBattleDataModel { MasterQuestChapterId = ChapterId, PartyId = 1, CoopRoomId = RoomId },
        };
        _players[2] = _players[2] with
        {
            Characters = [new CharacterDataModel { CharacterId = "duran-leader", MasterCharacterId = DuranLeaderMasterCharacterId, Rarity = 5, Level = 30 }],
            MultiParties = [new MultiPartyDataModel { PartyId = 1, Slots = [new MultiPartySlotDataModel { CharacterId = "duran-leader" }] }],
        };

        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.SetUpFriends(() => _players, () => _friendships);
        _gameDatabaseProviderMock.SetUpCoopRooms(() => _rooms);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .ReturnsAsync(DocumentSave.Saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpMissionList();
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 3, 0));
        _masterDataProviderMock.Setup(a => a.CharacterLevelExpOf(It.IsAny<int>())).Returns([0, 10, 25, 45, 70, 100]);
        _masterDataProviderMock.Setup(a => a.UserLevelExp).Returns([0, 3, 6, 10]);
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns(new QuestChapterMasterInfo(ChapterId, 210038001, 10, 100, 50, 300, 0, 0, 0, 0) { CanMultiplay = true, MultiPlayerCount = 3 });
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(It.IsAny<long>())).Returns([]);
        _masterDataProviderMock.Setup(a => a.QuestMissionsOf(It.IsAny<int>())).Returns([]);
        _masterDataProviderMock.Setup(a => a.TreasureChestsOf(It.IsAny<long>())).Returns([]);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest multi finish should send the other players of the room, with whether each is a friend or has an application waiting")]
    public async Task Test1()
    {
        When("I clear the room's quest as a guest of Riesz, my friend, with Duran, who applied to me");
        var response = await FinishAsync();

        Then("I expect Riesz as host with the room's host character, and Duran with the leader of his co-op party, but not me");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestQuestMultiFinishResponseViewModel>();
        body.Code.Should().Be(0);
        body.Users.Should().BeEquivalentTo(
            [
                new { UserId = UserIdOf(Riesz), UserName = "Riesz", UserLevel = 5, UserComment = "", MasterCharacterId = 600211101001L, CharacterRarity = 4, IsHost = true, GuestNumber = 0, IsFriend = true, ExistsFriendApplication = false },
                new { UserId = UserIdOf(Duran), UserName = "Duran", UserLevel = 40, UserComment = "", MasterCharacterId = DuranLeaderMasterCharacterId, CharacterRarity = 5, IsHost = false, GuestNumber = 2, IsFriend = false, ExistsFriendApplication = true },
            ],
            options => options.WithStrictOrdering());
    }

    [Fact(DisplayName = "Quest multi finish should grow and send the characters of the player's multi party")]
    public async Task Test2()
    {
        When("I clear the room's quest");
        var response = await FinishAsync();

        Then("I expect my two multi party characters, grown by the chapter's experience");
        var body = await response.ReadGameContentAsAsync<TestQuestMultiFinishResponseViewModel>();
        body.PartyCharacters.Where(character => character.CharacterId.Length > 0).Select(character => (character.MasterCharacterId, character.Exp))
            .Should().Equal((FirstMasterCharacterId, 50), (SecondMasterCharacterId, 50));
        body.UserExp.Should().Be(100);
        body.Lucre.Should().Be(300);
        body.IsFirstCleared.Should().BeTrue();
    }

    [Theory(DisplayName = "Quest multi finish should count a co-op clear for the missions of type ")]
    [InlineData(MissionTypes.QuestMultiPlay, "")]
    [InlineData(MissionTypes.QuestChapterMultiPlay, "210038001105")]
    public async Task Test3(int missionType, string conditionA)
    {
        Given("a counted co-op mission, for any quest or for this chapter");
        _masterDataProviderMock.SetUpCountedMission(missionType, conditionA);

        When("I clear the room's quest");
        var response = await FinishAsync();

        Then("I expect the mission counted once");
        var reply = await response.ReadGameContentAsAsync<TestQuestMultiFinishResponseViewModel>();
        reply.Missions.ShouldReportCountedMission(1);
    }

    [Theory(DisplayName = "Quest multi finish should not count a co-op mission when ")]
    [InlineData("the battle was lost", true, "210038001105")]
    [InlineData("the mission is for another chapter", false, "210038001106")]
    public async Task Test4(string _, bool isLost, string conditionA)
    {
        Given("a counted co-op mission, and a lost battle or a mission for another chapter");
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.QuestChapterMultiPlay, conditionA);
        _isCleared = !isLost;

        When("I finish the room's quest");
        var response = await FinishAsync();

        Then("I expect the mission not counted");
        var body = await response.ReadGameContentAsAsync<TestQuestMultiFinishResponseViewModel>();
        body.Missions.Select(mission => mission.MasterMissionId).Should().NotContain(CountedMissionId);
    }

    [Fact(DisplayName = "Quest multi finish should send no other players when the room is gone")]
    public async Task Test5()
    {
        Given("the room was deleted");
        _rooms.Clear();

        When("I clear the room's quest");
        var response = await FinishAsync();

        Then("I expect the rewards and no other players");
        var body = await response.ReadGameContentAsAsync<TestQuestMultiFinishResponseViewModel>();
        response.ShouldBeOk();
        body.Users.Should().BeEmpty();
        body.Lucre.Should().Be(300);
    }

    [Fact(DisplayName = "Quest multi finish should not look for a room when the battle was not started from one")]
    public async Task Test6()
    {
        Given("my battle has no room");
        _players[0] = _players[0] with { QuestBattle = new QuestBattleDataModel { MasterQuestChapterId = ChapterId } };

        When("I finish the quest");
        var response = await FinishAsync();

        Then("I expect no other players and no room looked up");
        (await response.ReadGameContentAsAsync<TestQuestMultiFinishResponseViewModel>()).Users.Should().BeEmpty();
        _gameDatabaseProviderMock.Verify(a => a.GetCoopRoomAsync(It.IsAny<string>()), Times.Never());
    }

    [Fact(DisplayName = "Quest multi finish should send no other players when the player was alone in the room")]
    public async Task Test7()
    {
        Given("I host the room with no guests");
        _rooms[0] = Room(status: 2);

        When("I clear the room's quest");
        var response = await FinishAsync();

        Then("I expect no other players and no player cards looked up");
        (await response.ReadGameContentAsAsync<TestQuestMultiFinishResponseViewModel>()).Users.Should().BeEmpty();
        _gameDatabaseProviderMock.Verify(a => a.ListPlayerCardsAsync(It.IsAny<IReadOnlyCollection<long>>()), Times.Never());
    }

    [Fact(DisplayName = "Quest multi finish should end the battle")]
    public async Task Test8()
    {
        When("I clear the room's quest");
        await FinishAsync();

        Then("I expect the battle cleared from my save");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.QuestBattle == null)), Times.Once());
    }

    [Theory(DisplayName = "Quest multi finish should pay the chapter's rewards when ")]
    [InlineData("the quest is cleared for the first time", 0, true, 50)]
    [InlineData("the quest was cleared before", 1, false, 0)]
    public async Task Test9(string _, int earlierClears, bool isFirstClear, int expectedGems)
    {
        Given("a chapter that pays 50 gems on the first clear and 3 potions on every clear, and a player with 2 potions");
        GivenChapterRewards();
        _players[0] = _players[0] with
        {
            Items = [Balance(PotionId, 2)],
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = earlierClears, ClearCount = earlierClears }],
        };

        When("I clear the room's quest");
        var response = await FinishAsync();

        Then("I expect the clear reward listed with my new total of 5 potions, and the first clear marked for the game to show");
        var body = await response.ReadGameContentAsAsync<TestQuestMultiFinishResponseViewModel>();
        body.ClearRewardIds.Should().Equal(ClearRewardId);
        body.IsFirstCleared.Should().Be(isFirstClear);
        body.Reward.Items.Should().Equal(new TestItemViewModel { MasterItemId = PotionId, Quantity = 5 });

        Then("I expect the gems and potions saved");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Gems == expectedGems && player.Items.Single().Quantity == 5)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest multi finish should pay no rewards when the battle was lost")]
    public async Task Test10()
    {
        Given("a chapter that pays gems and potions, and a lost battle");
        GivenChapterRewards();
        _isCleared = false;

        When("I finish the room's quest");
        var response = await FinishAsync();

        Then("I expect no rewards");
        var body = await response.ReadGameContentAsAsync<TestQuestMultiFinishResponseViewModel>();
        body.ClearRewardIds.Should().BeEmpty();
        body.Reward.Items.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest multi finish should not count a co-op clear toward a mission to clear the chapter solo")]
    public async Task Test11()
    {
        Given("a mission to clear this chapter solo, and a chapter cleared once solo and once in co-op");
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.QuestChapterClearSinglePlay, "210038001105");
        _players[0] = _players[0] with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 2, ClearCount = 2, CoopClearCount = 1 }],
            Missions = [Record(CountedMissionId, 1, MissionStatus.Progress)],
        };

        When("I clear the room's quest");
        var response = await FinishAsync();

        Then("I expect the mission not sent, and still at the one solo clear");
        var body = await response.ReadGameContentAsAsync<TestQuestMultiFinishResponseViewModel>();
        body.Missions.Select(mission => mission.MasterMissionId).Should().NotContain(CountedMissionId);
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Missions.Single(mission => mission.MasterMissionId == CountedMissionId).Count == 1)),
            Times.Once());

        Then("I expect the clear saved as the chapter's third, and its second in co-op");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.QuestChapters.Single().ClearCount == 3 && player.QuestChapters.Single().CoopClearCount == 2)),
            Times.Once());
    }

    #region Helpers

    private void GivenChapterRewards()
    {
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns(new QuestChapterMasterInfo(ChapterId, 210038001, 10, 100, 50, 300, FirstClearRewardGroupId, ClearRewardGroupId, 0, 0)
            {
                CanMultiplay = true,
                MultiPlayerCount = 3,
            });
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(FirstClearRewardGroupId))
            .Returns([new QuestRewardMasterInfo(FirstClearRewardId, FirstClearRewardGroupId, RewardType.Gem, 0, 50)]);
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(ClearRewardGroupId))
            .Returns([new QuestRewardMasterInfo(ClearRewardId, ClearRewardGroupId, RewardType.Item, PotionId, 3)]);
    }

    private Task<HttpResponseMessage> FinishAsync() => _httpClient.PostGameAsync(
        "/api/quest/multi/finish",
        Request(
            ("masterQuestChapterId", ChapterId),
            ("isCleared", _isCleared),
            ("clearTime", 4200),
            ("isIgnoreExp", false),
            ("masterMultiAchievementIds", new JsonArray()),
            ("stamps", new JsonArray())),
        Defaults.PlayerId);

    #endregion
}
