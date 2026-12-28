using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestFriends;

namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestSupporterGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const int Fire = 4;
    private const string HelperCharacterId = "c00000003";
    private const long HelperMasterCharacterId = 600100140001;

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private List<FriendshipDataModel> _friendships = Friendships();

    public QuestSupporterGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _gameDatabaseProviderMock.SetUpFriends(() => _players, () => _friendships);

        var riesz = _players.FindIndex(player => player.Number == Riesz);
        _players[riesz] = _players[riesz] with
        {
            Characters =
            [
                new CharacterDataModel
                {
                    CharacterId = HelperCharacterId,
                    MasterCharacterId = HelperMasterCharacterId,
                    Rarity = 4,
                    Level = 30,
                    RegisteredAt = Defaults.RegisteredAtUnixSeconds,
                },
            ],
            CharacterSequence = 3,
            SupportSlots = [new SupportPartySlotDataModel { Attribute = Fire, CharacterId = HelperCharacterId }],
            MemoryGems =
            [
                new MemoryGemDataModel { MemoryGemId = "m00000001", MasterMemoryGemId = 700100001, CharacterId = HelperCharacterId },
                new MemoryGemDataModel { MemoryGemId = "m00000002", MasterMemoryGemId = 700100002 },
            ],
            Equipments =
            [
                new EquipmentDataModel { EquipmentId = "e00000001", MasterEquipmentId = 3001001101, CharacterId = HelperCharacterId },
                new EquipmentDataModel { EquipmentId = "e00000002", MasterEquipmentId = 3001001102 },
            ],
        };

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest supporter gets should offer each friend's support character for the asked attribute, with its gem and gear")]
    public async Task Test1()
    {
        When("I ask for Fire helpers");
        var response = await GetSupportersAsync(Fire);

        Then("I expect Riesz, my only friend, offering the Fire character with its memory gem and equipment");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestQuestSupporterGetsResponseViewModel>();
        var supporter = body.Supporters.Should().ContainSingle().Subject;
        supporter.UserId.Should().Be(UserIdOf(Riesz));
        supporter.Attribute.Should().Be(Fire);
        supporter.SupportCount.Should().Be(0);
        supporter.Score.Should().Be(0);
        supporter.UserStatus.Name.Should().Be("Riesz");
        var character = supporter.Characters.Should().ContainSingle().Subject;
        character.CharacterId.Should().Be(HelperCharacterId);
        character.MemoryGemId.Should().Be("m00000001");
        supporter.MemoryGems.Should().ContainSingle().Which.MemoryGemId.Should().Be("m00000001");
        supporter.Equipments.Should().ContainSingle().Which.EquipmentId.Should().Be("e00000001");
        await response.ShouldContainNoNullsAsync();
    }

    [Fact(DisplayName = "Quest supporter gets should offer the friend's avatar for an attribute whose support slot was never set")]
    public async Task Test2()
    {
        When("I ask for Water helpers, a slot Riesz never set");
        var response = await GetSupportersAsync(2);

        Then("I expect Riesz's avatar, with nothing worn");
        var body = await response.ReadGameContentAsAsync<TestQuestSupporterGetsResponseViewModel>();
        var supporter = body.Supporters.Should().ContainSingle().Subject;
        supporter.Attribute.Should().Be(2);
        supporter.Characters.Should().ContainSingle().Which.CharacterId.Should().Be("c00000001");
        supporter.MemoryGems.Should().BeEmpty();
        supporter.Equipments.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest supporter gets should offer nobody when the player has only applications and no friends")]
    public async Task Test3()
    {
        Given("only waiting applications");
        _friendships = [.. _friendships.Where(friendship => friendship.ApprovedAt is null)];

        When("I ask for Fire helpers");
        var response = await GetSupportersAsync(Fire);

        Then("I expect an empty list");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestQuestSupporterGetsResponseViewModel>();
        body.Code.Should().Be(0);
        body.Supporters.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest supporter gets should offer for any attribute each friend's first chosen support character, read in one go without loading the friends")]
    public async Task Test4()
    {
        When("I ask for helpers of any attribute, as the picker's ALL filter does");
        var response = await GetSupportersAsync(0);

        Then("I expect Riesz's Fire character, for any attribute");
        var body = await response.ReadGameContentAsAsync<TestQuestSupporterGetsResponseViewModel>();
        var supporter = body.Supporters.Should().ContainSingle().Subject;
        supporter.Attribute.Should().Be(0);
        supporter.Characters.Should().ContainSingle().Which.CharacterId.Should().Be(HelperCharacterId);

        Then("I expect the helpers read once for Riesz, and no friend loaded whole");
        _gameDatabaseProviderMock.Verify(a => a.ListFriendHelpersAsync(It.Is<IReadOnlyCollection<long>>(numbers => numbers.SequenceEqual(new[] { Riesz }))), Times.Once());
        _gameDatabaseProviderMock.Verify(a => a.GetPlayerByNumberAsync(Riesz), Times.Never());
    }

    [Theory(DisplayName = "Quest supporter gets should count my uses of a friend's helper ")]
    [InlineData("today, so the picker greys them out", 0, 1)]
    [InlineData("only on an earlier game day as none", 2, 0)]
    public async Task Test5(string _, int daysAgo, int expectedCount)
    {
        Given("I used Riesz's helper some days ago");
        var me = _players.FindIndex(player => player.Number == Defaults.AccountNumber);
        _players[me] = _players[me] with
        {
            HelperUses = [new HelperUseDataModel { Friend = Riesz, Count = 1, LastUsedAt = Defaults.UtcNow.AddDays(-daysAgo).ToUnixTimeSeconds() }],
        };

        When("I ask for Fire helpers");
        var response = await GetSupportersAsync(Fire);

        Then("I expect Riesz's support count to say whether I used them today, read without loading any whole player");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestQuestSupporterGetsResponseViewModel>();
        body.Supporters.Should().ContainSingle().Which.SupportCount.Should().Be(expectedCount);
        _gameDatabaseProviderMock.Verify(a => a.GetPlayerByNumberAsync(It.IsAny<long>()), Times.Never());
    }

    [Fact(DisplayName = "Quest supporter gets should send each helper's power worked out from the game's stats")]
    public async Task Test6()
    {
        Given("Riesz's Fire character has 2,200 HP in the game data");
        _masterDataProviderMock.SetUpPower(HelperMasterCharacterId, 2200);

        When("I ask for Fire helpers");
        var response = await GetSupportersAsync(Fire);

        Then("I expect the helper to show 2,200 power");
        var body = await response.ReadGameContentAsAsync<TestQuestSupporterGetsResponseViewModel>();
        var supporter = body.Supporters.Should().ContainSingle().Subject;
        supporter.Score.Should().Be(2200);
    }

    #region Helpers

    private Task<HttpResponseMessage> GetSupportersAsync(int attribute) => _httpClient.PostGameAsync(
        "/api/quest/supporter/gets", new TestQuestSupporterGetsRequestViewModel { Attribute = attribute, Hdr = Defaults.Hdr }, Defaults.PlayerId);

    #endregion
}
