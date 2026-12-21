using Gareth.Api.Equipments;
using Gareth.Domain.Characters;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Database;

namespace Gareth.Api.Tests.Behavioral.Equipments;

public class EquipmentSetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Equipments =
        [
            new() { EquipmentId = "e00000001", MasterEquipmentId = 3001001101, CharacterId = StarterRoster.AvatarCharacterId },
            new() { EquipmentId = "e00000002", MasterEquipmentId = 3001001201, CharacterId = StarterRoster.AvatarCharacterId },
            new() { EquipmentId = "e00000003", MasterEquipmentId = 3001001101 },
        ],
        EquipmentSequence = 3,
    };

    private readonly TestEquipmentSetsRequestViewModel _request = new()
    {
        EquipmentId = "e00000002",
        IsLocked = true,
        Hdr = Defaults.Hdr,
    };

    public EquipmentSetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);



        _httpClient = webApplicationFactory.CreateClient();
    }

    [Theory(DisplayName = "Equipment sets should return and save the piece with its lock when the request ")]
    [InlineData("locks it", false, true, true)]
    [InlineData("unlocks it", true, false, false)]
    [InlineData("does not say", true, null, false)]
    public async Task Test1(string _, bool wasLocked, bool? isLocked, bool expected)
    {
        Given("a piece the player has");
        _player.Equipments[1] = _player.Equipments[1] with { IsLocked = wasLocked };
        _request.IsLocked = isLocked;

        When("I set the lock");
        var response = await SetLockAsync();

        Then("I expect the piece with the lock, still worn");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<EquipmentSetsResponseViewModel>();
        body.Equipment.Should().BeEquivalentTo(
            new { EquipmentId = "e00000002", IsLocked = expected, CharacterId = StarterRoster.AvatarCharacterId });

        Then("I expect only that piece to have been saved with the lock");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Equipments.Select(equipment => equipment.IsLocked).SequenceEqual(new[] { false, expected, false }))),
            Times.Once());
    }

    [Theory(DisplayName = "Equipment sets should return bad request when the piece is ")]
    [InlineData("not the player's", "e00000099")]
    [InlineData("not named", null)]
    public async Task Test2(string _, string? equipmentId)
    {
        Given("a request for it");
        _request.EquipmentId = equipmentId;

        When("I set the lock");
        var response = await SetLockAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "EquipmentNotFound", "The player does not have this piece of equipment.");
    }

    #region Helpers

    private Task<HttpResponseMessage> SetLockAsync() =>
        _httpClient.PostGameAsync("/api/equipment/sets", _request, Defaults.PlayerId);

    #endregion
}
