using Gareth.Api.Tests.TestModels.Equipments;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Characters;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestEquipmentMasterData;

namespace Gareth.Api.Tests.Behavioral.Equipments;

public class EquipmentRefineSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string EquipmentId = "e00000002";
    private const int Rarity = 2;
    private const int DirectValueType = 1;
    private const int HealthEfficacy = 1;
    private const int AttackEfficacy = 2;
    private const int DefenseEfficacy = 3;
    private const long HealthSubOptionId = 101;
    private const long AttackSubOptionId = 102;
    private const long DefensePercentSubOptionId = 103;
    private const long HealthMainOptionId = 3004010101;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IRandomProvider> _randomProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Equipments =
        [
            new() { EquipmentId = "e00000001", MasterEquipmentId = 3001001101, Rarity = Rarity },
            new()
            {
                EquipmentId = EquipmentId,
                MasterEquipmentId = 3001001201,
                Rarity = Rarity,
                MasterEquipmentMainOptionId = HealthMainOptionId,
                CharacterId = StarterRoster.AvatarCharacterId,
                IsLocked = true,
                RegisteredAt = Defaults.RegisteredAtUnixSeconds,
            },
        ],
        EquipmentSequence = 2,
        Items = [Balance(SmallStoneId, 136), Balance(LargeStoneId, 20)],
        Points = [Balance(LucreId, 20_000)],
    };

    private List<EquipmentSubOptionMasterInfo> _subOptions =
    [
        new(HealthSubOptionId, HealthEfficacy, DirectValueType, 19, 26),
        new(AttackSubOptionId, AttackEfficacy, DirectValueType, 3, 4),
        new(DefensePercentSubOptionId, DefenseEfficacy, EquipmentSubOptionMasterInfo.PercentValueType, 10070, 10090),
    ];

    private EquipmentMainOptionMasterInfo? _mainOption = new(HealthMainOptionId, HealthEfficacy, DirectValueType, false);

    private Queue<int> _rolls = new();

    private readonly TestEquipmentRefineRequestViewModel _request = new()
    {
        EquipmentId = EquipmentId,
        Items = [new(SmallStoneId, 36)],
        Hdr = Defaults.Hdr,
    };

    public EquipmentRefineSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpEquipmentLevels();
        _masterDataProviderMock
            .Setup(a => a.EquipmentSubOptionsOf(It.IsAny<int>()))
            .Returns((int rarity) => rarity == Rarity ? _subOptions : []);
        _masterDataProviderMock
            .Setup(a => a.FindEquipmentMainOption(It.IsAny<long>()))
            .Returns((long mainOptionId) => mainOptionId == HealthMainOptionId ? _mainOption : null);

        _randomProviderMock = webApplicationFactory.Mock<IRandomProvider>();
        _randomProviderMock
            .Setup(a => a.NextInt(It.IsAny<int>()))
            .Returns(() => _rolls.TryDequeue(out var roll) ? roll : 0);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Equipment refine should raise the piece to level four for 690 lucre and 36 small stones, and unlock a bonus stat, as in the game's tutorial")]
    public async Task Test1()
    {
        Given("rolls for the second bonus stat the piece may have, at its highest value");
        _rolls = new([1, 2]);

        When("I upgrade the piece");
        var response = await UpgradeAsync();

        Then("I expect the piece with its new stat, and the totals that are left");
        var subOption = new TestEquipmentSubOptionViewModel
        {
            MasterEquipmentSubOptionId = DefensePercentSubOptionId,
            Value = 10090,
            ValueUpCount = 0,
            IsDefault = false,
            IsHighStatus = true,
        };
        await response.ShouldBeOkWithGameResponseAsync(new TestEquipmentRefineResponseViewModel
        {
            Code = 0,
            Equipment = new TestEquipmentViewModel
            {
                EquipmentId = EquipmentId,
                MasterEquipmentId = 3001001201,
                Rarity = Rarity,
                Exp = 360,
                Level = 4,
                MasterEquipmentMainOptionId = HealthMainOptionId,
                SubOptions = [subOption],
                CharacterId = StarterRoster.AvatarCharacterId,
                IsLocked = true,
                RegisteredAt = Defaults.RegisteredAtUnixSeconds,
                MasterFixedEquipmentId = 0,
            },
            SubOptions = [subOption],
            Items = [new TestItemViewModel { MasterItemId = SmallStoneId, Quantity = 100 }],
            Point = new TestPointViewModel { MasterPointId = LucreId, Quantity = 19_310 },
            SuccessStatus = 0,
            Missions = [],
        });

        Then("I expect the player to have been saved once, with the piece, the stones and the lucre");
        var expected = _player with
        {
            Equipments =
            [
                _player.Equipments[0],
                _player.Equipments[1] with
                {
                    Exp = 360,
                    Level = 4,
                    SubOptions = [new() { MasterEquipmentSubOptionId = DefensePercentSubOptionId, Value = 10090, IsHighStatus = true }],
                },
            ],
            Items = [Balance(SmallStoneId, 100), Balance(LargeStoneId, 20)],
            Points = [Balance(LucreId, 19_310)],
        };
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(ItShould.Be(
                expected,
                options => options.Including(player => player.Equipments)
                    .Including(player => player.Items)
                    .Including(player => player.Points))),
            Times.Once());
    }

    [Theory(DisplayName = "Equipment refine should charge each point of experience at the price of the level it is earned in when the upgrade ")]
    [InlineData("stays within a level", 0, 1, 100, 100, 1, 100)]
    [InlineData("starts inside a level", 100, 1, 100, 200, 2, 155)]
    [InlineData("starts inside a later level", 500, 5, 100, 600, 5, 500)]
    [InlineData("goes past the highest level", 900, 7, 500, 990, 8, 900)]
    public async Task Test2(string _, int exp, int level, int addedExp, int expectedExp, int expectedLevel, int expectedPrice)
    {
        Given("a piece without bonus stats to improve");
        _subOptions = [];
        _player.Equipments[1] = _player.Equipments[1] with { Exp = exp, Level = level };
        _request.Items = [new(LargeStoneId, addedExp / 100)];

        When("I upgrade it");
        var response = await UpgradeAsync();

        Then("I expect the level and the price");
        var body = await response.ReadGameContentAsAsync<TestEquipmentRefineResponseViewModel>();
        body.Equipment.Should().BeEquivalentTo(new { Exp = expectedExp, Level = expectedLevel });
        body.Point.Quantity.Should().Be(20_000 - expectedPrice);

        Then("I expect all the stones to be used");
        body.Items.Should().Equal(new TestItemViewModel { MasterItemId = LargeStoneId, Quantity = 20 - (addedExp / 100) });

        Then("I expect no improvement");
        body.SubOptions.Should().BeEmpty();
    }

    [Theory(DisplayName = "Equipment refine should improve one of the bonus stats by a new roll when the piece already has four, and the stat is ")]
    [InlineData("a plain amount", 0, HealthSubOptionId, 20, 41, 1)]
    [InlineData("a percentage", 1, DefensePercentSubOptionId, 10080, 10160, 3)]
    public async Task Test3(string _, int roll, long subOptionId, int oldValue, int expectedValue, int expectedCount)
    {
        Given("a piece with four bonus stats, two of which the game data still knows");
        _subOptions = [_subOptions[0], _subOptions[2]];
        _player.Equipments[1] = _player.Equipments[1] with
        {
            SubOptions =
            [
                SubOption(901, 5, 0),
                SubOption(HealthSubOptionId, 20, 0),
                SubOption(DefensePercentSubOptionId, 10080, 2),
                SubOption(902, 6, 0),
            ],
        };
        _rolls = new([roll, roll == 0 ? 2 : 1]);

        When("I upgrade it to level four");
        var response = await UpgradeAsync();

        Then("I expect that stat to have grown, and to be named as improved");
        var body = await response.ReadGameContentAsAsync<TestEquipmentRefineResponseViewModel>();
        var expected = new TestEquipmentSubOptionViewModel
        {
            MasterEquipmentSubOptionId = subOptionId,
            Value = expectedValue,
            ValueUpCount = expectedCount,
            IsDefault = true,
            IsHighStatus = false,
        };
        expectedValue.Should().BeGreaterThan(oldValue);
        body.SubOptions.Should().Equal(expected);
        body.Equipment.SubOptions.Should().HaveCount(4).And.ContainSingle(subOption => subOption.MasterEquipmentSubOptionId == subOptionId)
            .Which.Should().Be(expected);
    }

    [Fact(DisplayName = "Equipment refine should improve the piece once for each level that improves bonus stats when the upgrade passes two of them")]
    public async Task Test4()
    {
        Given("enough stones for level eight, and a bonus stat the main option does not allow");
        _request.Items = [new(LargeStoneId, 9), new(SmallStoneId, 9)];

        When("I upgrade the piece");
        var response = await UpgradeAsync();

        Then("I expect level eight and the two bonus stats the main option allows");
        var body = await response.ReadGameContentAsAsync<TestEquipmentRefineResponseViewModel>();
        body.Equipment.Level.Should().Be(8);
        body.SubOptions.Select(subOption => subOption.MasterEquipmentSubOptionId).Should().Equal(AttackSubOptionId, DefensePercentSubOptionId);
        body.Equipment.SubOptions.Should().Equal(body.SubOptions);
    }

    [Fact(DisplayName = "Equipment refine should allow every bonus stat when the game data no longer has the piece's main option")]
    public async Task Test5()
    {
        Given("an unknown main option");
        _mainOption = null;

        When("I upgrade the piece to level four");
        var response = await UpgradeAsync();

        Then("I expect the first bonus stat of all");
        var body = await response.ReadGameContentAsAsync<TestEquipmentRefineResponseViewModel>();
        body.SubOptions.Should().ContainSingle().Which.MasterEquipmentSubOptionId.Should().Be(HealthSubOptionId);
    }

    [Theory(DisplayName = "Equipment refine should return bad request and save nothing when the player ")]
    [InlineData("has too few stones", 40, 20_000, 41, SmallStoneId, "ItemsInsufficient", "The player does not have enough of these items.")]
    [InlineData("has none of the stones", 40, 20_000, 1, MediumStoneId, "ItemsInsufficient", "The player does not have enough of these items.")]
    [InlineData("has too little lucre", 40, 689, 36, SmallStoneId, "LucreInsufficient", "The player does not have enough lucre.")]
    [InlineData("uses no stones", 40, 20_000, 0, SmallStoneId, "UpgradeStonesInvalid", "An upgrade needs upgrade stones, and at least one of each kind it names.")]
    [InlineData("uses another item", 40, 20_000, 1, 1041001L, "UpgradeStonesInvalid", "An upgrade needs upgrade stones, and at least one of each kind it names.")]
    public async Task Test6(string _, int stones, int lucre, int quantity, long itemId, string expectedError, string expectedDetail)
    {
        Given("what the player has and uses");
        _player = _player with { Items = [Balance(SmallStoneId, stones)], Points = [Balance(LucreId, lucre)] };
        _request.Items = [new(itemId, quantity)];

        When("I upgrade the piece");
        var response = await UpgradeAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedDetail);

        Then("I expect nothing to have been saved");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Equipment refine should return bad request when the request ")]
    [InlineData("names a piece the player does not have", "e00000099", "EquipmentNotFound", "The player does not have this piece of equipment.")]
    [InlineData("names no piece", null, "EquipmentNotFound", "The player does not have this piece of equipment.")]
    [InlineData("has no stones", EquipmentId, "UpgradeStonesInvalid", "An upgrade needs upgrade stones, and at least one of each kind it names.")]
    public async Task Test7(string _, string? equipmentId, string expectedError, string expectedDetail)
    {
        Given("the request");
        _request.EquipmentId = equipmentId;
        _request.Items = null;

        When("I upgrade the piece");
        var response = await UpgradeAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedDetail);
    }

    [Fact(DisplayName = "Equipment refine should return bad request when the piece is at its highest level")]
    public async Task Test8()
    {
        Given("a piece of two stars at level eight");
        _player.Equipments[1] = _player.Equipments[1] with { Exp = 990, Level = 8 };

        When("I upgrade it");
        var response = await UpgradeAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "EquipmentLevelAtMaximum", "This piece of equipment is already at its highest level.");
    }

    [Fact(DisplayName = "Equipment refine should return bad request when the server has no equipment levels")]
    public async Task Test9()
    {
        Given("data built by an older version");
        _masterDataProviderMock.Setup(a => a.EquipmentLevels).Returns([]);

        When("I upgrade the piece");
        var response = await UpgradeAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "MasterDataMissing",
            "The server does not have the game data for this. Data built by an older version of Gareth has to be updated.");
    }

    [Fact(DisplayName = "Equipment refine should send the progress of the equipment upgrade missions")]
    public async Task Test10()
    {
        Given("a mission for upgrading equipment");
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.RefineEquipment);

        When("I send the request");
        var response = await UpgradeAsync();

        Then("I expect the mission's new progress in the reply");
        var reply = await response.ReadGameContentAsAsync<TestEquipmentRefineResponseViewModel>();
        reply.Missions.ShouldReportCountedMission(1);
    }

    #region Helpers

    private Task<HttpResponseMessage> UpgradeAsync() =>
        _httpClient.PostGameAsync("/api/equipment/refine", _request, Defaults.PlayerId);

    private static EquipmentSubOptionDataModel SubOption(long id, int value, int valueUpCount) =>
        new() { MasterEquipmentSubOptionId = id, Value = value, ValueUpCount = valueUpCount, IsDefault = true };

    #endregion
}
