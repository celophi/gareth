using System.Text.Json;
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
        var supporters = (await response.ReadGameJsonAsync()).GetProperty("supporters");
        supporters.GetArrayLength().Should().Be(1);
        var supporter = supporters[0];
        supporter.GetProperty("userId").GetInt64().Should().Be(UserIdOf(Riesz));
        supporter.GetProperty("attribute").GetInt32().Should().Be(Fire);
        supporter.GetProperty("supportCount").GetInt32().Should().Be(0);
        supporter.GetProperty("score").GetInt64().Should().Be(0);
        supporter.GetProperty("userStatus").GetProperty("name").GetString().Should().Be("Riesz");
        IdsOf(supporter, "characters", "characterId").Should().Equal(HelperCharacterId);
        supporter.GetProperty("characters")[0].GetProperty("memoryGemId").GetString().Should().Be("m00000001");
        IdsOf(supporter, "memoryGems", "memoryGemId").Should().Equal("m00000001");
        IdsOf(supporter, "equipments", "equipmentId").Should().Equal("e00000001");
        supporter.ShouldContainNoNulls();
    }

    [Fact(DisplayName = "Quest supporter gets should offer the friend's avatar for an attribute whose support slot was never set")]
    public async Task Test2()
    {
        When("I ask for Water helpers, a slot Riesz never set");
        var response = await GetSupportersAsync(2);

        Then("I expect Riesz's avatar, with nothing worn");
        var supporter = (await response.ReadGameJsonAsync()).GetProperty("supporters")[0];
        supporter.GetProperty("attribute").GetInt32().Should().Be(2);
        IdsOf(supporter, "characters", "characterId").Should().Equal("c00000001");
        supporter.GetProperty("memoryGems").GetArrayLength().Should().Be(0);
        supporter.GetProperty("equipments").GetArrayLength().Should().Be(0);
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
        (await response.ReadGameJsonAsync()).GetRawText().Should().Be("""{"code":0,"supporters":[]}""");
    }

    [Fact(DisplayName = "Quest supporter gets should offer for any attribute each friend's first chosen support character, read in one go without loading the friends")]
    public async Task Test4()
    {
        When("I ask for helpers of any attribute, as the picker's ALL filter does");
        var response = await GetSupportersAsync(0);

        Then("I expect Riesz's Fire character, for any attribute");
        var supporter = (await response.ReadGameJsonAsync()).GetProperty("supporters")[0];
        supporter.GetProperty("attribute").GetInt32().Should().Be(0);
        IdsOf(supporter, "characters", "characterId").Should().Equal(HelperCharacterId);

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
        (await response.ReadGameJsonAsync()).GetProperty("supporters")[0].GetProperty("supportCount").GetInt32().Should().Be(expectedCount);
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
        var supporter = (await response.ReadGameJsonAsync()).GetProperty("supporters")[0];
        supporter.GetProperty("score").GetInt64().Should().Be(2200);
    }

    #region Helpers

    private static IEnumerable<string?> IdsOf(JsonElement supporter, string list, string idName) =>
        supporter.GetProperty(list).EnumerateArray().Select(item => item.GetProperty(idName).GetString());

    private Task<HttpResponseMessage> GetSupportersAsync(int attribute) => _httpClient.PostGameAsync(
        "/api/quest/supporter/gets", new TestQuestSupporterGetsRequestViewModel { Attribute = attribute, Hdr = Defaults.Hdr }, Defaults.PlayerId);

    #endregion
}
