using System.Text.Json;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestFinishEquipmentSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long ChapterId = 210010008102;
    private const long ClearRewardGroupId = 500;
    private const long LotteryRewardId = 7001;
    private const long LotteryEquipmentGroupId = 77;
    private const long FixedRewardId = 8001;
    private const long SeriesGroupId = 540000000001;
    private const long HelmetId = 3001001101;
    private const long ArmorId = 3001001201;
    private const long HelmetMainOptionId = 3004010101;
    private const long ArmorMainOptionId = 3004020101;
    private const int HeadType = 1;
    private const int BodyType = 2;
    private const int Rarity = 2;
    private const int DirectValueType = 1;
    private const int HealthEfficacy = 1;
    private const int AttackEfficacy = 2;
    private const int DefenseEfficacy = 3;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IRandomProvider> _randomProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private List<LotteryEquipmentMasterInfo> _lotteryEquipments =
    [
        Gear(EquipmentTypes.Head, 8000),
        new(2, 1, LotteryEquipmentMasterInfo.FixedRewardType, 0, 0, EquipmentTypes.None, FixedRewardId, 2000),
    ];

    private List<EquipmentMasterInfo> _equipments = [new(HelmetId, HeadType), new(ArmorId, BodyType)];

    private EquipmentMainOptionMasterInfo _helmetMainOption = new(HelmetMainOptionId, HealthEfficacy, DirectValueType, false);

    private List<EquipmentSubOptionMasterInfo> _subOptions =
    [
        new(101, HealthEfficacy, DirectValueType, 19, 26),
        new(102, AttackEfficacy, DirectValueType, 3, 4),
        new(103, DefenseEfficacy, EquipmentSubOptionMasterInfo.PercentValueType, 10070, 10090),
    ];

    private List<EquipmentSubOptionRateMasterInfo> _subOptionRates = [new(0, 5000), new(1, 3000), new(2, 2000)];

    private Queue<int> _rolls = new();

    private readonly TestQuestFinishRequestViewModel _request = new()
    {
        MasterQuestChapterId = ChapterId,
        IsCleared = true,
        ClearTime = 4200,
        IsIgnoreExp = false,
        Hdr = Defaults.Hdr,
    };

    public QuestFinishEquipmentSpecification(WebApplicationFactoryFixture webApplicationFactory)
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
            .Returns(() => new QuestChapterMasterInfo(ChapterId, 0, 0, 0, 0, 0, 0, ClearRewardGroupId, 0, 0));
        _masterDataProviderMock
            .Setup(a => a.QuestMissionsOf(It.IsAny<int>()))
            .Returns(Array.Empty<QuestMissionMasterInfo>());
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId == ClearRewardGroupId
                ? [new(LotteryRewardId, ClearRewardGroupId, QuestRewardMasterInfo.LotteryEquipmentRewardType, LotteryEquipmentGroupId, 1)]
                : []);
        _masterDataProviderMock
            .Setup(a => a.FindReward(It.IsAny<long>()))
            .Returns((long rewardId) => rewardId == FixedRewardId ? new QuestRewardMasterInfo(FixedRewardId, 0, 2, 9101, 1) : null);
        _masterDataProviderMock
            .Setup(a => a.LotteryEquipmentsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId == LotteryEquipmentGroupId ? _lotteryEquipments : []);
        _masterDataProviderMock
            .Setup(a => a.EquipmentsOf(It.IsAny<long>()))
            .Returns((long seriesGroupId) => seriesGroupId == SeriesGroupId ? _equipments : []);
        _masterDataProviderMock
            .Setup(a => a.EquipmentMainOptionsOf(It.IsAny<int>()))
            .Returns((int equipmentType) => equipmentType switch
            {
                HeadType => [_helmetMainOption],
                BodyType => [new(ArmorMainOptionId, DefenseEfficacy, DirectValueType, false)],
                _ => [],
            });
        _masterDataProviderMock
            .Setup(a => a.EquipmentSubOptionsOf(It.IsAny<int>()))
            .Returns((int rarity) => rarity == Rarity ? _subOptions : []);
        _masterDataProviderMock
            .Setup(a => a.EquipmentSubOptionRatesOf(It.IsAny<int>()))
            .Returns((int rarity) => rarity == Rarity ? _subOptionRates : []);

        _randomProviderMock = webApplicationFactory.Mock<IRandomProvider>();
        _randomProviderMock
            .Setup(a => a.NextInt(It.IsAny<int>()))
            .Returns(() => _rolls.TryDequeue(out var roll) ? roll : 0);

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

    [Fact(DisplayName = "Quest finish should grant a new piece of equipment and name it in the lottery equipment reward when the roll lands on equipment")]
    public async Task Test1()
    {
        Given("rolls for equipment, the helmet, its main option, two sub options and their values");
        _rolls = new([7999, 0, 0, 9999, 1, 1, 0, 1]);

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the piece, at level one and worn by nobody");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Reward.Equipments.Should().ContainSingle().Which.GetRawText().Should().Be(
            $$"""{"equipmentId":"e00000001","masterEquipmentId":3001001101,"rarity":2,"exp":0,"level":1,"masterEquipmentMainOptionId":3004010101,"subOptions":[{"masterEquipmentSubOptionId":103,"value":10080,"valueUpCount":0,"isDefault":true,"isHighStatus":false},{"masterEquipmentSubOptionId":102,"value":4,"valueUpCount":0,"isDefault":true,"isHighStatus":true}],"characterId":"","isLocked":false,"registeredAt":{{Defaults.UtcNow.ToUnixTimeSeconds()}},"masterFixedEquipmentId":0}""");

        Then("I expect the result screen to be told of the piece and of no other reward");
        body.Reward.LotteryEquipmentRewards.Should().ContainSingle().Which.GetRawText().Should().Be(
            """{"masterRewardId":7001,"masterRewardIds":[],"userEquipmentIds":["e00000001"]}""");
        body.Reward.Items.Should().BeEmpty();

        Then("I expect the first roll to have been over every row of the group");
        _randomProviderMock.Verify(a => a.NextInt(10000), Times.Exactly(2));
    }

    [Fact(DisplayName = "Quest finish should grant the fixed reward and no equipment when the roll lands past the equipment")]
    public async Task Test2()
    {
        Given("a roll past the equipment's rate");
        _rolls = new([8000]);

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect only the fixed reward");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Reward.Equipments.Should().BeEmpty();
        body.Reward.LotteryEquipmentRewards.Single().GetRawText().Should().Be(
            """{"masterRewardId":7001,"masterRewardIds":[8001],"userEquipmentIds":[]}""");
        body.Reward.Items.Single().GetRawText().Should().Be("""{"masterItemId":9101,"quantity":1}""");
    }

    [Fact(DisplayName = "Quest finish should save the new piece after those the player already has, under an id never used before")]
    public async Task Test3()
    {
        Given("a player who keeps the third piece ever granted");
        var owned = new EquipmentDataModel
        {
            EquipmentId = "e00000003",
            MasterEquipmentId = ArmorId,
            Rarity = 5,
            Level = 12,
            Exp = 340,
            MasterEquipmentMainOptionId = ArmorMainOptionId,
            SubOptions = [new() { MasterEquipmentSubOptionId = 101, Value = 20, ValueUpCount = 2, IsDefault = true, IsHighStatus = true }],
            CharacterId = "c00000001",
            IsLocked = true,
            RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        };
        _player = _player with { Equipments = [owned], EquipmentSequence = 3 };
        _rolls = new([0, 0, 0, 5000, 0, 0]);

        When("I finish the quest with a clear");
        await FinishQuestAsync();

        Then("I expect the player to have been saved once, with both pieces and the clear");
        var expected = _player with
        {
            Equipments =
            [
                owned,
                new EquipmentDataModel
                {
                    EquipmentId = "e00000004",
                    MasterEquipmentId = HelmetId,
                    Rarity = Rarity,
                    MasterEquipmentMainOptionId = HelmetMainOptionId,
                    SubOptions = [new() { MasterEquipmentSubOptionId = 102, Value = 3, IsDefault = true }],
                    RegisteredAt = Defaults.UtcNow.ToUnixTimeSeconds(),
                },
            ],
            EquipmentSequence = 4,
            QuestChapters = [new() { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 4200 }],
        };
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(ItShould.Be(
                expected,
                options => options.Including(player => player.Number)
                    .Including(player => player.Equipments)
                    .Including(player => player.EquipmentSequence)
                    .Including(player => player.QuestChapters))),
            Times.Once());
    }

    [Theory(DisplayName = "Quest finish should choose among the kinds of equipment the reward allows when it allows ")]
    [InlineData("the head", EquipmentTypes.Head, 1, HelmetId)]
    [InlineData("the body", EquipmentTypes.Body, 1, ArmorId)]
    [InlineData("every kind", EquipmentTypes.All, 2, HelmetId)]
    public async Task Test4(string _, EquipmentTypes allowed, int expectedCandidates, long expectedPiece)
    {
        Given("a reward of those kinds that gives no sub options");
        _lotteryEquipments = [Gear(allowed, 20000)];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect a piece of that kind, picked among that many");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        var piece = body.Reward.Equipments.Should().ContainSingle().Which;
        piece.GetProperty("masterEquipmentId").GetInt64().Should().Be(expectedPiece);
        piece.GetProperty("subOptions").GetArrayLength().Should().Be(0);
        _randomProviderMock.Verify(a => a.NextInt(expectedCandidates), Times.AtLeastOnce());
    }

    [Theory(DisplayName = "Quest finish should choose the sub options when the main option ")]
    [InlineData("may not be repeated", false, 102L, 103L)]
    [InlineData("may be repeated", true, 101L, 102L)]
    public async Task Test5(string _, bool canBeRepeated, params long[] expectedSubOptions)
    {
        Given("a helmet whose main option is the first sub option's kind, and a roll for two");
        _helmetMainOption = _helmetMainOption with { EnableDuplicatedWithSubOption = canBeRepeated };
        _rolls = new([0, 0, 0, 8000]);

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect these two, each once");
        (await SubOptionsOfAsync(response)).Select(option => option.GetProperty("masterEquipmentSubOptionId").GetInt64())
            .Should().Equal(expectedSubOptions);
    }

    [Theory(DisplayName = "Quest finish should keep a sub option's value inside its range when the roll is the ")]
    [InlineData("lowest direct value", DirectValueType, 19, 26, 8, 0, 19, false)]
    [InlineData("highest direct value", DirectValueType, 19, 26, 8, 7, 26, true)]
    [InlineData("middle percentage, in steps of a tenth of a percent", EquipmentSubOptionMasterInfo.PercentValueType, 10140, 10180, 5, 2, 10160, false)]
    [InlineData("highest percentage", EquipmentSubOptionMasterInfo.PercentValueType, 10140, 10180, 5, 4, 10180, true)]
    public async Task Test6(string _, int valueType, int min, int max, int expectedRange, int roll, int expectedValue, bool isHigh)
    {
        Given("one possible sub option");
        _subOptions = [new(201, AttackEfficacy, valueType, min, max)];
        _subOptionRates = [new(1, 1)];
        _rolls = new([0, 0, 0, 0, 0, roll]);

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the value, marked as high only at the top of the range");
        var option = (await SubOptionsOfAsync(response)).Should().ContainSingle().Which;
        option.GetProperty("value").GetInt32().Should().Be(expectedValue);
        option.GetProperty("isHighStatus").GetBoolean().Should().Be(isHigh);
        _randomProviderMock.Verify(a => a.NextInt(expectedRange), Times.Once());
    }

    [Fact(DisplayName = "Quest finish should give every possible sub option once when the roll asks for more than there are")]
    public async Task Test7()
    {
        Given("a roll for four sub options with two to choose from");
        _subOptionRates = [new(4, 1)];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect two");
        (await SubOptionsOfAsync(response)).Should().HaveCount(2);
    }

    [Theory(DisplayName = "Quest finish should roll over the fixed rewards only when the server's data has no ")]
    [InlineData("equipment", true)]
    [InlineData("main options", false)]
    public async Task Test8(string _, bool withoutEquipment)
    {
        Given("data built before equipment was supported");
        if (withoutEquipment)
        {
            _equipments = [];
        }
        else
        {
            _equipments = [new(1, 9)];
            _lotteryEquipments[0] = _lotteryEquipments[0] with { AllowedTypes = (EquipmentTypes)(1 << 8) };
        }

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the fixed reward, so that the result screen has something to show");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Reward.LotteryEquipmentRewards.Single().GetRawText().Should().Be(
            """{"masterRewardId":7001,"masterRewardIds":[8001],"userEquipmentIds":[]}""");
        _randomProviderMock.Verify(a => a.NextInt(2000), Times.Once());
    }

    [Fact(DisplayName = "Quest finish should give nothing when the reward is only equipment and the server's data has none")]
    public async Task Test9()
    {
        Given("a reward of only equipment, and no equipment");
        _lotteryEquipments = [Gear(EquipmentTypes.All, 10000)];
        _equipments = [];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the lottery equipment reward with nothing in it");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Reward.Equipments.Should().BeEmpty();
        body.Reward.LotteryEquipmentRewards.Single().GetRawText().Should().Be(
            """{"masterRewardId":7001,"masterRewardIds":[],"userEquipmentIds":[]}""");
    }

    [Fact(DisplayName = "Quest finish should give a piece without sub options when the server's data has no rates for its rarity")]
    public async Task Test10()
    {
        Given("no sub option rates");
        _subOptionRates = [];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect no sub options");
        (await SubOptionsOfAsync(response)).Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should grant no equipment when the chapter is not cleared")]
    public async Task Test11()
    {
        Given("the player loses the battle");
        _request.IsCleared = false;

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect no equipment and no roll");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Reward.Equipments.Should().BeEmpty();
        body.Reward.LotteryEquipmentRewards.Should().BeEmpty();
        _randomProviderMock.Verify(a => a.NextInt(It.IsAny<int>()), Times.Never());
    }

    #region Helpers

    private static LotteryEquipmentMasterInfo Gear(EquipmentTypes allowed, int rate) =>
        new(1, 1, LotteryEquipmentMasterInfo.RolledEquipmentType, SeriesGroupId, Rarity, allowed, 0, rate);

    private Task<HttpResponseMessage> FinishQuestAsync() =>
        _httpClient.PostGameAsync("/api/quest/finish", _request, Defaults.PlayerId);

    private static async Task<List<JsonElement>> SubOptionsOfAsync(HttpResponseMessage response)
    {
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();

        return [.. body.Reward.Equipments.Single().GetProperty("subOptions").EnumerateArray()];
    }

    private sealed record QuestFinishResponse(RewardResponse Reward);

    private sealed record RewardResponse(
        IReadOnlyList<JsonElement> Items,
        IReadOnlyList<JsonElement> Equipments,
        IReadOnlyList<JsonElement> LotteryEquipmentRewards);

    #endregion
}
