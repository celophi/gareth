using Gareth.Api.Equipments;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Characters;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;
using static Gareth.Api.Tests.Common.TestEquipmentMasterData;

namespace Gareth.Api.Tests.Behavioral.Equipments;

public class EquipmentSellSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Equipments =
        [
            .. Enumerable.Range(1, 5).Select(number => new EquipmentDataModel { EquipmentId = $"e0000000{number}", Rarity = 2 }),
            new() { EquipmentId = "e00000006", Rarity = 2, Level = 8, Exp = 990 },
            new() { EquipmentId = "e00000007", Rarity = 1 },
        ],
        EquipmentSequence = 7,
        Items = [Balance(LargeStoneId, 1), Balance(1041001, 9)],
        Points = [Balance(LucreId, 50)],
    };

    private readonly TestEquipmentSellRequestViewModel _request = new()
    {
        EquipmentIds = ["e00000001", "e00000002", "e00000003", "e00000004", "e00000005"],
        Hdr = Defaults.Hdr,
    };

    public EquipmentSellSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpEquipmentLevels();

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

    [Fact(DisplayName = "Equipment sell should remove the pieces and return the player's new totals of lucre and stones")]
    public async Task Test1()
    {
        When("I sell five pieces of two stars");
        var response = await SellAsync();

        Then("I expect the 1000 lucre and the stones for 240 experience, on top of what the player had");
        await response.ShouldBeOkWithGameResponseAsync(new EquipmentSellResponseViewModel(
            0,
            RewardStructViewModel.Empty with
            {
                Items = [new(LargeStoneId, 3), new(MediumStoneId, 0), new(SmallStoneId, 4)],
                Points = [new(LucreId, 1050)],
            }));

        Then("I expect the player to have been saved once, without the pieces and with the totals");
        var expected = _player with
        {
            Equipments = [_player.Equipments[5], _player.Equipments[6]],
            Items = [Balance(LargeStoneId, 3), Balance(1041001, 9), Balance(SmallStoneId, 4)],
            Points = [Balance(LucreId, 1050)],
        };
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(ItShould.Be(
                expected,
                options => options.Including(player => player.Equipments)
                    .Including(player => player.EquipmentSequence)
                    .Including(player => player.Items)
                    .Including(player => player.Points))),
            Times.Once());
    }

    [Theory(DisplayName = "Equipment sell should pay for the stars and the level, and round the experience down to whole small stones, when the piece is ")]
    [InlineData("of one star at level one", "e00000007", 150, 1, 0, 2)]
    [InlineData("of two stars at level eight", "e00000006", 1440, 9, 0, 4)]
    public async Task Test2(string _, string equipmentId, int expectedLucre, int expectedLarge, int expectedMedium, int expectedSmall)
    {
        Given("the piece");
        _request.EquipmentIds = [equipmentId];

        When("I sell it");
        var response = await SellAsync();

        Then("I expect the totals");
        var body = await response.ReadGameContentAsAsync<EquipmentSellResponseViewModel>();
        body.Reward.Points.Should().Equal(new PointStructViewModel(LucreId, expectedLucre));
        body.Reward.Items.Select(item => item.Quantity).Should().Equal(expectedLarge, expectedMedium, expectedSmall);
    }

    [Fact(DisplayName = "Equipment sell should return the totals again and pay nothing more when the pieces were sold before, since the client's Retry sends the sale again")]
    public async Task Test3()
    {
        Given("pieces the player no longer has");
        _player = _player with { Equipments = [_player.Equipments[6]] };

        When("I sell them");
        var response = await SellAsync();

        Then("I expect the totals the player has");
        var body = await response.ReadGameContentAsAsync<EquipmentSellResponseViewModel>();
        body.Reward.Points.Should().Equal(new PointStructViewModel(LucreId, 50));
        body.Reward.Items.Select(item => item.Quantity).Should().Equal(1, 0, 0);

        Then("I expect nothing to have been saved");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Equipment sell should sell nothing when the request names no pieces")]
    public async Task Test4()
    {
        Given("a request without pieces");
        _request.EquipmentIds = null;

        When("I send it");
        var response = await SellAsync();

        Then("I expect no change");
        response.ShouldBeOk();
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Equipment sell should return bad request and sell none of the pieces when one of them is ")]
    [InlineData("locked", true, "", "EquipmentLocked", "The piece of equipment is locked. Unlock it before selling it.")]
    [InlineData("worn", false, StarterRoster.AvatarCharacterId, "EquipmentWorn", "A character wears this piece of equipment. Take it off before selling it.")]
    public async Task Test5(string _, bool isLocked, string characterId, string expectedError, string expectedDetail)
    {
        Given("the third of the five pieces");
        _player.Equipments[2] = _player.Equipments[2] with { IsLocked = isLocked, CharacterId = characterId };

        When("I sell all five");
        var response = await SellAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedDetail);

        Then("I expect nothing to have been saved");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Equipment sell should return bad request when the server has no price for the piece")]
    public async Task Test6()
    {
        Given("a piece of three stars, which the game data does not have");
        _player.Equipments[0] = _player.Equipments[0] with { Rarity = 3 };

        When("I sell it");
        var response = await SellAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "MasterDataMissing",
            "The server does not have the game data for this. Data built by an older version of Gareth has to be updated.");
    }

    #region Helpers

    private Task<HttpResponseMessage> SellAsync() =>
        _httpClient.PostGameAsync("/api/equipment/sell", _request, Defaults.PlayerId);

    #endregion
}
