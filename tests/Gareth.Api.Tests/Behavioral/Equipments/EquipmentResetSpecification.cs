using Gareth.Api.Tests.TestModels.Equipments;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Characters;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestEquipmentMasterData;

namespace Gareth.Api.Tests.Behavioral.Equipments;

public class EquipmentResetSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string EquipmentId = "e00000002";
    private const long MasterEquipmentId = 3001001201;
    private const int Rarity = 3;
    private const int DirectValueType = 1;
    private const long HealthSubOptionId = 101;
    private const long AttackSubOptionId = 102;
    private const long RetiredSubOptionId = 109;
    private const long HealthMainOptionId = 3004010101;
    private const long HammerId = EquipmentResetMasterInfo.HammerItemId;
    private const int ResetLucre = 100_000;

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
            new()
            {
                EquipmentId = EquipmentId,
                MasterEquipmentId = MasterEquipmentId,
                Rarity = Rarity,
                Level = 12,
                Exp = 2400,
                MasterEquipmentMainOptionId = HealthMainOptionId,
                SubOptions =
                [
                    new() { MasterEquipmentSubOptionId = HealthSubOptionId, Value = 60, ValueUpCount = 2, IsDefault = true },
                    new() { MasterEquipmentSubOptionId = AttackSubOptionId, Value = 4, IsHighStatus = true },
                    new() { MasterEquipmentSubOptionId = RetiredSubOptionId, Value = 7, ValueUpCount = 1, IsDefault = true },
                ],
                CharacterId = StarterRoster.AvatarCharacterId,
                IsLocked = true,
                RegisteredAt = Defaults.RegisteredAtUnixSeconds,
            },
        ],
        EquipmentSequence = 2,
        Items = [Balance(HammerId, 2)],
        Points = [Balance(LucreId, 150_000)],
    };

    private EquipmentResetMasterInfo? _cost = new(1, ResetLucre);

    private readonly TestEquipmentResetRequestViewModel _request = new() { EquipmentId = EquipmentId, Hdr = Defaults.Hdr };

    public EquipmentResetSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.FindEquipmentReset(It.IsAny<long>(), It.IsAny<int>()))
            .Returns((long masterEquipmentId, int rarity) => masterEquipmentId == MasterEquipmentId && rarity == Rarity ? _cost : null);
        _masterDataProviderMock
            .Setup(a => a.EquipmentSubOptionsOf(It.IsAny<int>()))
            .Returns((int rarity) => rarity == Rarity
                ? [new(HealthSubOptionId, 1, DirectValueType, 19, 26), new(AttackSubOptionId, 2, DirectValueType, 3, 4)]
                : []);

        _randomProviderMock = webApplicationFactory.Mock<IRandomProvider>();
        _randomProviderMock
            .Setup(a => a.NextInt(It.IsAny<int>()))
            .Returns(3);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Equipment reset should take a hammer and the lucre, put the piece back to level one, and keep only its first bonus stats, rolled again")]
    public async Task Test1()
    {
        When("I reset the piece");
        var response = await _httpClient.PostGameAsync("/api/equipment/reset", _request, Defaults.PlayerId);

        Then("I expect the piece at level one with its first stats, the hammers and the lucre left");
        await response.ShouldBeOkWithGameResponseAsync(new TestEquipmentResetResponseViewModel
        {
            Code = 0,
            Equipment = new TestEquipmentViewModel
            {
                EquipmentId = EquipmentId,
                MasterEquipmentId = MasterEquipmentId,
                Rarity = Rarity,
                Exp = 0,
                Level = 1,
                MasterEquipmentMainOptionId = HealthMainOptionId,
                SubOptions =
                [
                    new TestEquipmentSubOptionViewModel
                    {
                        MasterEquipmentSubOptionId = HealthSubOptionId,
                        Value = 22,
                        ValueUpCount = 0,
                        IsDefault = true,
                        IsHighStatus = false,
                    },
                    new TestEquipmentSubOptionViewModel
                    {
                        MasterEquipmentSubOptionId = RetiredSubOptionId,
                        Value = 7,
                        ValueUpCount = 0,
                        IsDefault = true,
                        IsHighStatus = false,
                    },
                ],
                CharacterId = StarterRoster.AvatarCharacterId,
                IsLocked = true,
                RegisteredAt = Defaults.RegisteredAtUnixSeconds,
                MasterFixedEquipmentId = 0,
            },
            Item = new TestItemViewModel { MasterItemId = HammerId, Quantity = 1 },
            Point = new TestPointViewModel { MasterPointId = LucreId, Quantity = 50_000 },
            Missions = [],
        });

        Then("I expect it all saved once");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Equipments[0].Level == 1
                && player.Equipments[0].Exp == 0
                && player.Equipments[0].SubOptions.Count == 2
                && player.Items.Single(item => item.MasterId == HammerId).Quantity == 1
                && player.Points.Single(point => point.MasterId == LucreId).Quantity == 50_000)),
            Times.Once());
    }

    [Theory(DisplayName = "Equipment reset should refuse ")]
    [InlineData("a player without a hammer", 0, 150_000, "ItemsInsufficient", "The player does not have enough of these items.", null)]
    [InlineData("a player without the lucre", 2, 99_999, "LucreInsufficient", "The player does not have enough lucre.", null)]
    [InlineData("a piece the game data cannot reset", 2, 150_000, "EquipmentResetUnavailable", "This piece of equipment cannot be reset.", "Equipment 3001001201 of rarity 3 has no reset cost.")]
    public async Task Test2(string _, int hammers, int lucre, string code, string title, string? detail)
    {
        Given("the player's hammers and lucre, and whether the piece has a cost");
        _player = _player with { Items = [Balance(HammerId, hammers)], Points = [Balance(LucreId, lucre)] };
        _cost = code == "EquipmentResetUnavailable" ? null : _cost;

        When("I reset the piece");
        var response = await _httpClient.PostGameAsync("/api/equipment/reset", _request, Defaults.PlayerId);

        Then("I expect the following error and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(code, title, detail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Equipment reset should refuse a piece the player does not have")]
    public async Task Test3()
    {
        Given("an unknown piece");
        _request.EquipmentId = "e99999999";

        When("I reset it");
        var response = await _httpClient.PostGameAsync("/api/equipment/reset", _request, Defaults.PlayerId);

        Then("I expect the piece not found");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("EquipmentNotFound", "The player does not have this piece of equipment.");
    }
}
