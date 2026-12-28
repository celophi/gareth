using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Quests;

public partial class QuestFinishSpecification
{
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

    [Fact(DisplayName = "Quest finish should grant a new piece of equipment and name it in the lottery equipment reward when the roll lands on equipment")]
    public async Task Test61()
    {
        Given("rolls for equipment, the helmet, its main option, two sub options and their values");
        GivenTheEquipmentLottery();
        _rolls = new([7999, 0, 0, 9999, 1, 1, 0, 1]);

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the piece, at level one and worn by nobody");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.Equipments.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new TestEquipmentViewModel
            {
                EquipmentId = "e00000001",
                MasterEquipmentId = 3001001101,
                Rarity = 2,
                Exp = 0,
                Level = 1,
                MasterEquipmentMainOptionId = 3004010101,
                SubOptions =
                [
                    new() { MasterEquipmentSubOptionId = 103, Value = 10080, ValueUpCount = 0, IsDefault = true, IsHighStatus = false },
                    new() { MasterEquipmentSubOptionId = 102, Value = 4, ValueUpCount = 0, IsDefault = true, IsHighStatus = true },
                ],
                CharacterId = string.Empty,
                IsLocked = false,
                RegisteredAt = Defaults.UtcNow.ToUnixTimeSeconds(),
                MasterFixedEquipmentId = 0,
            });

        Then("I expect the result screen to be told of the piece and of no other reward");
        body.Reward.LotteryEquipmentRewards.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new TestLotteryEquipmentRewardViewModel { MasterRewardId = 7001, MasterRewardIds = [], UserEquipmentIds = ["e00000001"] });
        body.Reward.Items.Should().BeEmpty();

        Then("I expect the first roll to have been over every row of the group");
        _randomProviderMock.Verify(a => a.NextInt(10000), Times.Exactly(2));
    }

    [Fact(DisplayName = "Quest finish should grant the fixed reward and no equipment when the roll lands past the equipment")]
    public async Task Test62()
    {
        Given("a roll past the equipment's rate");
        GivenTheEquipmentLottery();
        _rolls = new([8000]);

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect only the fixed reward");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.Equipments.Should().BeEmpty();
        body.Reward.LotteryEquipmentRewards.Single().Should().BeEquivalentTo(
            new TestLotteryEquipmentRewardViewModel { MasterRewardId = 7001, MasterRewardIds = [8001], UserEquipmentIds = [] });
        body.Reward.Items.Single().Should().Be(new TestItemViewModel { MasterItemId = 9101, Quantity = 1 });
    }

    [Fact(DisplayName = "Quest finish should save the new piece after those the player already has, under an id never used before")]
    public async Task Test63()
    {
        Given("a player who keeps the third piece ever granted");
        GivenTheEquipmentLottery();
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
        _player = _player! with { Equipments = [owned], EquipmentSequence = 3 };
        _rolls = new([0, 0, 0, 5000, 0, 0]);

        When("I finish the quest with a clear");
        await FinishQuestAsync();

        Then("I expect the player to have been saved once, with both pieces and the clear");
        var expected = _player! with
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
    public async Task Test64(string _, EquipmentTypes allowed, int expectedCandidates, long expectedPiece)
    {
        Given("a reward of those kinds that gives no sub options");
        GivenTheEquipmentLottery();
        _lotteryEquipments = [Gear(allowed, 20000)];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect a piece of that kind, picked among that many");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        var piece = body.Reward.Equipments.Should().ContainSingle().Which;
        piece.MasterEquipmentId.Should().Be(expectedPiece);
        piece.SubOptions.Should().BeEmpty();
        _randomProviderMock.Verify(a => a.NextInt(expectedCandidates), Times.AtLeastOnce());
    }

    [Theory(DisplayName = "Quest finish should choose the sub options when the main option ")]
    [InlineData("may not be repeated", false, 102L, 103L)]
    [InlineData("may be repeated", true, 101L, 102L)]
    public async Task Test65(string _, bool canBeRepeated, params long[] expectedSubOptions)
    {
        Given("a helmet whose main option is the first sub option's kind, and a roll for two");
        GivenTheEquipmentLottery();
        _helmetMainOption = _helmetMainOption with { EnableDuplicatedWithSubOption = canBeRepeated };
        _rolls = new([0, 0, 0, 8000]);

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect these two, each once");
        (await SubOptionsOfAsync(response)).Select(option => option.MasterEquipmentSubOptionId)
            .Should().Equal(expectedSubOptions);
    }

    [Theory(DisplayName = "Quest finish should keep a sub option's value inside its range when the roll is the ")]
    [InlineData("lowest direct value", DirectValueType, 19, 26, 8, 0, 19, false)]
    [InlineData("highest direct value", DirectValueType, 19, 26, 8, 7, 26, true)]
    [InlineData("middle percentage, in steps of a tenth of a percent", EquipmentSubOptionMasterInfo.PercentValueType, 10140, 10180, 5, 2, 10160, false)]
    [InlineData("highest percentage", EquipmentSubOptionMasterInfo.PercentValueType, 10140, 10180, 5, 4, 10180, true)]
    public async Task Test66(string _, int valueType, int min, int max, int expectedRange, int roll, int expectedValue, bool isHigh)
    {
        Given("one possible sub option");
        GivenTheEquipmentLottery();
        _subOptions = [new(201, AttackEfficacy, valueType, min, max)];
        _subOptionRates = [new(1, 1)];
        _rolls = new([0, 0, 0, 0, 0, roll]);

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the value, marked as high only at the top of the range");
        var option = (await SubOptionsOfAsync(response)).Should().ContainSingle().Which;
        option.Value.Should().Be(expectedValue);
        option.IsHighStatus.Should().Be(isHigh);
        _randomProviderMock.Verify(a => a.NextInt(expectedRange), Times.Once());
    }

    [Fact(DisplayName = "Quest finish should give every possible sub option once when the roll asks for more than there are")]
    public async Task Test67()
    {
        Given("a roll for four sub options with two to choose from");
        GivenTheEquipmentLottery();
        _subOptionRates = [new(4, 1)];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect two");
        (await SubOptionsOfAsync(response)).Should().HaveCount(2);
    }

    [Theory(DisplayName = "Quest finish should roll over the fixed rewards only when the server's data has no ")]
    [InlineData("equipment", true)]
    [InlineData("main options", false)]
    public async Task Test68(string _, bool withoutEquipment)
    {
        Given("data built before equipment was supported");
        GivenTheEquipmentLottery();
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
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.LotteryEquipmentRewards.Single().Should().BeEquivalentTo(
            new TestLotteryEquipmentRewardViewModel { MasterRewardId = 7001, MasterRewardIds = [8001], UserEquipmentIds = [] });
        _randomProviderMock.Verify(a => a.NextInt(2000), Times.Once());
    }

    [Fact(DisplayName = "Quest finish should give nothing when the reward is only equipment and the server's data has none")]
    public async Task Test69()
    {
        Given("a reward of only equipment, and no equipment");
        GivenTheEquipmentLottery();
        _lotteryEquipments = [Gear(EquipmentTypes.All, 10000)];
        _equipments = [];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the lottery equipment reward with nothing in it");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.Equipments.Should().BeEmpty();
        body.Reward.LotteryEquipmentRewards.Single().Should().BeEquivalentTo(
            new TestLotteryEquipmentRewardViewModel { MasterRewardId = 7001, MasterRewardIds = [], UserEquipmentIds = [] });
    }

    [Fact(DisplayName = "Quest finish should give a piece without sub options when the server's data has no rates for its rarity")]
    public async Task Test70()
    {
        Given("no sub option rates");
        GivenTheEquipmentLottery();
        _subOptionRates = [];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect no sub options");
        (await SubOptionsOfAsync(response)).Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should grant no equipment when the chapter is not cleared")]
    public async Task Test71()
    {
        Given("the player loses the battle");
        GivenTheEquipmentLottery();
        _request.IsCleared = false;

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect no equipment and no roll");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.Equipments.Should().BeEmpty();
        body.Reward.LotteryEquipmentRewards.Should().BeEmpty();
        _randomProviderMock.Verify(a => a.NextInt(It.IsAny<int>()), Times.Never());
    }

    #region Helpers

    private void GivenTheEquipmentLottery()
    {
        _questChapter = new(ChapterId, 0, 0, 0, 0, 0, 0, ClearRewardGroupId, 0, 0);
        _clearRewards = [_lotteryEquipmentReward];
        _lotteryEquipments = [Gear(EquipmentTypes.Head, 8000), FixedReward(2, 8001, 2000)];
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
        _randomProviderMock
            .Setup(a => a.NextInt(It.IsAny<int>()))
            .Returns(() => _rolls.TryDequeue(out var roll) ? roll : 0);
    }

    private static LotteryEquipmentMasterInfo Gear(EquipmentTypes allowed, int rate) =>
        new(1, 1, LotteryEquipmentMasterInfo.RolledEquipmentType, SeriesGroupId, Rarity, allowed, 0, rate);

    private static async Task<List<TestEquipmentSubOptionViewModel>> SubOptionsOfAsync(HttpResponseMessage response)
    {
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();

        return [.. body.Reward.Equipments.Single().SubOptions];
    }

    #endregion
}
