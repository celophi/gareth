using System.Text.Json;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestFinishSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long ChapterId = 1101001;
    private const long EpisodeId = 1101;
    private const long ClearRewardGroupId = 500;
    private const long FirstClearRewardGroupId = 600;
    private const long LotteryEquipmentGroupId = 77;
    private const int GemRewardType = 1;
    private const int ItemRewardType = 2;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IRandomProvider> _randomProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly QuestChapterMasterInfo _questChapter =
        new(ChapterId, EpisodeId, 10, 100, 50, 300, FirstClearRewardGroupId, ClearRewardGroupId);

    private List<QuestRewardMasterInfo> _clearRewards =
    [
        new(5001, ClearRewardGroupId, ItemRewardType, 9001, 3),
    ];

    private readonly List<QuestRewardMasterInfo> _firstClearRewards =
    [
        new(6001, FirstClearRewardGroupId, GemRewardType, 0, 50),
    ];

    private readonly QuestRewardMasterInfo _lotteryEquipmentReward =
        new(7001, ClearRewardGroupId, QuestRewardMasterInfo.LotteryEquipmentRewardType, LotteryEquipmentGroupId, 1);

    private List<LotteryEquipmentMasterInfo> _lotteryEquipments =
    [
        new(1, 1, LotteryEquipmentMasterInfo.FixedRewardType, 8001, 30),
        new(2, 1, LotteryEquipmentMasterInfo.FixedRewardType, 8002, 70),
        new(3, 1, 2, 0, 100),
        new(4, 2, 2, 0, 100),
    ];

    private readonly Dictionary<long, QuestRewardMasterInfo> _rewardsById = new()
    {
        [8001] = new(8001, 0, ItemRewardType, 9101, 1),
        [8002] = new(8002, 0, ItemRewardType, 9102, 2),
    };

    private int _roll;

    private readonly TestQuestFinishRequestViewModel _request = new()
    {
        MasterQuestChapterId = ChapterId,
        IsCleared = true,
        ClearTime = 4200,
        IsIgnoreExp = false,
        Hdr = Defaults.Hdr,
    };

    public QuestFinishSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);

        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns(() => _questChapter);
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId switch
            {
                ClearRewardGroupId => _clearRewards,
                FirstClearRewardGroupId => _firstClearRewards,
                _ => [],
            });
        _masterDataProviderMock
            .Setup(a => a.LotteryEquipmentsOf(It.IsAny<long>()))
            .Returns(() => _lotteryEquipments);
        _masterDataProviderMock
            .Setup(a => a.FindReward(It.IsAny<long>()))
            .Returns((long rewardId) => _rewardsById.GetValueOrDefault(rewardId));

        _randomProviderMock = webApplicationFactory.Mock<IRandomProvider>();
        _randomProviderMock
            .Setup(a => a.NextInt(It.IsAny<int>()))
            .Returns(() => _roll);

        _responseSigningProviderMock = webApplicationFactory.Mock<IResponseSigningProvider>();
        _responseSigningProviderMock
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);

        _timeProviderMock = webApplicationFactory.Mock<TimeProvider>();
        _timeProviderMock
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest finish should grant the experience, lucre, clear and first clear rewards when the chapter is cleared for the first time")]
    public async Task Test1()
    {
        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect a first clear with the chapter's rewards");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Should().BeEquivalentTo(new
        {
            Code = 0,
            IsFirstCleared = true,
            UserExp = 100,
            CharacterExp = 50,
            UnitExp = 50,
            Lucre = 300,
            ClearRewardIds = new[] { 5001L },
            QuestChapter = new QuestChapterStructViewModel(ChapterId, EpisodeId, [], [], 1, 1, 4200, 0),
            UserStatus = ExpectedViewModels.StarterUserStatus(),
        });

        Then("I expect the reward to list the clear item and the first clear gems");
        RawTextsOf(body.Reward.Items).Should().Equal("""{"masterItemId":9001,"quantity":3}""");
        RawTextsOf(body.Reward.Gems).Should().Equal("""{"chargeAmount":0,"freeAmount":50}""");
        body.Reward.LotteryEquipmentRewards.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should grant only the clear rewards when the chapter was cleared before")]
    public async Task Test2()
    {
        Given("the player has cleared the chapter once");
        _player = _player! with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 5000 }],
        };

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect no first clear and no first clear gems");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.IsFirstCleared.Should().BeFalse();
        body.ClearRewardIds.Should().Equal(5001);
        body.Reward.Gems.Should().BeEmpty();
        body.QuestChapter.Should().BeEquivalentTo(
            new QuestChapterStructViewModel(ChapterId, EpisodeId, [], [], 2, 2, 4200, 0));
    }

    [Fact(DisplayName = "Quest finish should grant nothing and count only the play when the chapter is not cleared")]
    public async Task Test3()
    {
        Given("the player loses the battle");
        _request.IsCleared = false;
        _request.ClearTime = 1000;

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect no experience, lucre or rewards, and a play without a clear");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Should().BeEquivalentTo(new
        {
            IsFirstCleared = false,
            UserExp = 0,
            UnitExp = 0,
            Lucre = 0,
            ClearRewardIds = Array.Empty<long>(),
            QuestChapter = new QuestChapterStructViewModel(ChapterId, EpisodeId, [], [], 1, 0, 0, 0),
        });
        body.Reward.Items.Should().BeEmpty();
        body.Reward.Gems.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should treat a request without a clear flag as not cleared")]
    public async Task Test4()
    {
        Given("the client sends no clear flag or clear time");
        _request.IsCleared = null;
        _request.ClearTime = null;

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect a play without a clear");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.IsFirstCleared.Should().BeFalse();
        body.QuestChapter.Should().BeEquivalentTo(
            new QuestChapterStructViewModel(ChapterId, EpisodeId, [], [], 1, 0, 0, 0));
    }

    [Theory(DisplayName = "Quest finish should keep the best clear time when ")]
    [InlineData("the new clear is slower", 6000, 5000)]
    [InlineData("the new clear is faster", 3000, 3000)]
    public async Task Test5(string _, int clearTime, int expectedClearTime)
    {
        Given("the player has cleared the chapter in 5000");
        _player = _player! with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 5000 }],
        };
        _request.ClearTime = clearTime;

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the best of the two clear times");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.QuestChapter.ClearTime.Should().Be(expectedClearTime);
    }

    [Fact(DisplayName = "Quest finish should save the chapter's new play count, clear count and clear time")]
    public async Task Test6()
    {
        When("I finish the quest with a clear");
        await FinishQuestAsync();

        Then("I expect the player to have been saved with the chapter record");
        var expected = _player! with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 4200 }],
        };
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(ItShould.Be(
                expected,
                options => options.Including(player => player.Number).Including(player => player.QuestChapters))),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should return six party characters, main and sub of each slot, since the result screen indexes all six")]
    public async Task Test7()
    {
        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect the starter party, the avatar alone, as six entries with blanks for the empty places");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        var blank = new QuestPartyCharacterStructViewModel(string.Empty, 0, 0, 0, 0, false, false);
        body.PartyCharacters.Should().Equal(
            new QuestPartyCharacterStructViewModel(StarterRoster.AvatarCharacterId, 600211101001, 0, 1, StarterRoster.StarterLevel, false, false),
            blank,
            blank,
            blank,
            blank,
            blank);
    }

    [Fact(DisplayName = "Quest finish should return the selected party's characters, including subs")]
    public async Task Test8()
    {
        Given("the player selected a party of the companion with the avatar as its sub");
        _player = _player! with
        {
            Parties =
            [
                new PartyDataModel { PartyId = 1, Slots = [new PartySlotDataModel { MainCharacterId = "c00000001" }] },
                new PartyDataModel
                {
                    PartyId = 2,
                    Slots = [new PartySlotDataModel { MainCharacterId = "c00000002", SubCharacterId = "c00000001" }],
                },
            ],
            SelectedPartyId = 2,
        };

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect the companion, then the avatar, then four blanks");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.PartyCharacters.Select(character => character.CharacterId).Should()
            .Equal("c00000002", "c00000001", "", "", "", "");
    }

    [Theory(DisplayName = "Quest finish should roll one fixed reward per lottery equipment group, weighted by rate, when the roll is ")]
    [InlineData("inside the first row's rate", 29, 8001L, """{"masterItemId":9101,"quantity":1}""")]
    [InlineData("past the first row's rate", 30, 8002L, """{"masterItemId":9102,"quantity":2}""")]
    public async Task Test9(string _, int roll, long expectedRewardId, string expectedItem)
    {
        Given("the clear rewards include a lottery equipment reward");
        _clearRewards = [.. _clearRewards, _lotteryEquipmentReward];
        _roll = roll;

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the lottery equipment reward to name the rolled reward and no equipment");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        RawTextsOf(body.Reward.LotteryEquipmentRewards).Should().Equal(
            $$"""{"masterRewardId":7001,"masterRewardIds":[{{expectedRewardId}}],"userEquipmentIds":[]}""");

        Then("I expect the rolled reward's item to be granted with the clear item");
        RawTextsOf(body.Reward.Items).Should().Equal("""{"masterItemId":9001,"quantity":3}""", expectedItem);

        Then("I expect the roll to have been drawn over the fixed rows' total rate");
        _randomProviderMock.Verify(a => a.NextInt(100), Times.Once());
    }

    [Fact(DisplayName = "Quest finish should roll the last fixed reward of a group whose rates sum to zero")]
    public async Task Test15()
    {
        Given("the lottery equipment group's fixed rows have no rate");
        _clearRewards = [_lotteryEquipmentReward];
        _lotteryEquipments =
        [
            new(1, 1, LotteryEquipmentMasterInfo.FixedRewardType, 8001, 0),
            new(2, 1, LotteryEquipmentMasterInfo.FixedRewardType, 8002, 0),
        ];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the last row's reward, rolled over a total of one");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        RawTextsOf(body.Reward.LotteryEquipmentRewards).Should().Equal(
            """{"masterRewardId":7001,"masterRewardIds":[8002],"userEquipmentIds":[]}""");
        _randomProviderMock.Verify(a => a.NextInt(1), Times.Once());
    }

    [Fact(DisplayName = "Quest finish should return the first party's characters when the selected party no longer exists")]
    public async Task Test16()
    {
        Given("the player selected party five but only stored party one");
        _player = _player! with
        {
            Parties = [new PartyDataModel { PartyId = 1, Slots = [new PartySlotDataModel { MainCharacterId = "c00000002" }] }],
            SelectedPartyId = 5,
        };

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect party one's characters");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.PartyCharacters.Select(character => character.CharacterId).Should()
            .Equal("c00000002", "", "", "", "", "");
    }

    [Fact(DisplayName = "Quest finish should roll no reward from a lottery equipment group of only equipment, since equipment is not implemented")]
    public async Task Test10()
    {
        Given("the lottery equipment reward has only equipment rows");
        _clearRewards = [_lotteryEquipmentReward];
        _lotteryEquipments = [new(4, 2, 2, 0, 100)];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the lottery equipment reward with no rolled rewards");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        RawTextsOf(body.Reward.LotteryEquipmentRewards).Should().Equal(
            """{"masterRewardId":7001,"masterRewardIds":[],"userEquipmentIds":[]}""");
        body.Reward.Items.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should skip a rolled reward that is missing from the master data")]
    public async Task Test11()
    {
        Given("the rolled reward has no MasterReward row");
        _clearRewards = [_lotteryEquipmentReward];
        _rewardsById.Clear();

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the lottery equipment reward with no rolled rewards");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        RawTextsOf(body.Reward.LotteryEquipmentRewards).Should().Equal(
            """{"masterRewardId":7001,"masterRewardIds":[],"userEquipmentIds":[]}""");
    }

    [Fact(DisplayName = "Quest finish should never list a lottery equipment reward among its own rolled rewards, since the client would recurse forever")]
    public async Task Test12()
    {
        Given("the clear rewards include a lottery equipment reward");
        _clearRewards = [_lotteryEquipmentReward];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the rolled rewards not to contain the lottery equipment reward");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Reward.LotteryEquipmentRewards.Single().GetProperty("masterRewardIds").EnumerateArray()
            .Select(id => id.GetInt64()).Should().NotContain(7001);
    }

    [Fact(DisplayName = "Quest finish should answer every collection as an array and no field as null except the ranking score and abyss, which a normal quest's result screen accepts as null")]
    public async Task Test13()
    {
        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect no null in the response but the ranking score and the abyss");
        var body = await response.ReadGameJsonAsync();
        body.ShouldContainNoNulls("$.ranking.rankingScore", "$.abyss.abyss");

        Then("I expect the collections the result screen reads to be arrays");
        foreach (var field in new[] { "clearQuestMissionIds", "clearRewardIds", "dropRewardIds", "towerClearRewardIds", "abyssClearRewardIds", "partyCharacters", "missions", "tickets" })
        {
            body.GetProperty(field).ValueKind.Should().Be(JsonValueKind.Array, field);
        }
    }

    [Fact(DisplayName = "Quest finish should return bad request when no player has the user id")]
    public async Task Test14()
    {
        Given("no player has the user id");
        _player = default;

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    #region Helpers

    private Task<HttpResponseMessage> FinishQuestAsync() =>
        _httpClient.PostGameAsync("/api/quest/finish", _request, Defaults.PlayerId);

    private static IEnumerable<string> RawTextsOf(IEnumerable<JsonElement> elements) =>
        elements.Select(element => element.GetRawText());

    private sealed record QuestFinishResponse(
        int Code,
        bool IsFirstCleared,
        int UserExp,
        int CharacterExp,
        int UnitExp,
        int Lucre,
        IReadOnlyList<long> ClearRewardIds,
        IReadOnlyList<QuestPartyCharacterStructViewModel> PartyCharacters,
        UserStatusViewModel UserStatus,
        QuestChapterStructViewModel QuestChapter,
        RewardResponse Reward);

    private sealed record RewardResponse(
        IReadOnlyList<JsonElement> Items,
        IReadOnlyList<JsonElement> Gems,
        IReadOnlyList<JsonElement> LotteryEquipmentRewards);

    #endregion
}
