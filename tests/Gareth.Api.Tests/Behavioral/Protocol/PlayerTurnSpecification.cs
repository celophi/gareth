using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;
using static Gareth.Api.Tests.Common.TestEquipmentMasterData;

namespace Gareth.Api.Tests.Behavioral.Protocol;

public class PlayerTurnSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<Domain.Providers.IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Equipments =
        [
            new() { EquipmentId = "e00000001", Rarity = 2 },
            new() { EquipmentId = "e00000002", Rarity = 2 },
        ],
        EquipmentSequence = 2,
    };

    public PlayerTurnSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .Returns(async () =>
            {
                var player = _player;
                await Task.Delay(50);

                return player;
            });
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .ReturnsAsync((PlayerDataModel player) =>
            {
                if (player.Version != _player.Version)
                {
                    return PlayerSave.Conflict;
                }

                _player = player with { Version = player.Version + 1 };

                return PlayerSave.Saved;
            });

        _masterDataProviderMock = webApplicationFactory.Mock<Domain.Providers.IMasterDataProvider>();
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

    [Fact(DisplayName = "Two game requests should both keep their change when one player sends them at the same time")]
    public async Task Test1()
    {
        When("I sell two pieces with two requests at once");
        var responses = await Task.WhenAll(SellAsync("e00000001"), SellAsync("e00000002"));

        Then("I expect both to succeed");
        responses.Should().AllSatisfy(response => response.ShouldBeOk());

        Then("I expect neither piece to be left, and both to be paid for");
        _player.Equipments.Should().BeEmpty();
        _player.Points.Should().Equal(Balance(LucreId, 400));
    }

    [Fact(DisplayName = "A game request should be answered when the one before it failed")]
    public async Task Test2()
    {
        Given("a request that failed");
        (await _httpClient.PostGameAsync("/api/equipment/sets", new TestEquipmentSetsRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId))
            .StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);

        When("I send the next one");
        var response = await SellAsync("e00000001");

        Then("I expect it to succeed");
        response.ShouldBeOk();
    }

    #region Helpers

    private Task<HttpResponseMessage> SellAsync(string equipmentId) =>
        _httpClient.PostGameAsync(
            "/api/equipment/sell", new TestEquipmentSellRequestViewModel { EquipmentIds = [equipmentId], Hdr = Defaults.Hdr }, Defaults.PlayerId);

    #endregion
}
