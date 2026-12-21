using Gareth.Api.Characters;
using Gareth.Domain.Characters;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Equipments;

public class EquipmentEquipSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string CompanionId = "c00000002";

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private readonly PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Equipments =
        [
            new() { EquipmentId = "e00000001", CharacterId = StarterRoster.AvatarCharacterId },
            new() { EquipmentId = "e00000002", CharacterId = StarterRoster.AvatarCharacterId, IsLocked = true },
            new() { EquipmentId = "e00000003" },
        ],
        EquipmentSequence = 3,
    };

    private readonly TestEquipmentEquipRequestViewModel _request = new()
    {
        Equipments = [new("e00000002", string.Empty)],
        Hdr = Defaults.Hdr,
    };

    public EquipmentEquipSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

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

    [Theory(DisplayName = "Equipment equip should take the piece off, and leave its lock and the other pieces alone, when the request ")]
    [InlineData("names no character", "")]
    [InlineData("leaves the character out", null)]
    public async Task Test1(string _, string? characterId)
    {
        Given("a locked piece the avatar wears beside another");
        _request.Equipments = [new("e00000002", characterId), new("e00000002", characterId)];

        When("I take it off");
        var response = await EquipAsync();

        Then("I expect the avatar with the other piece only, and the piece worn by nobody");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<CharacterEquipResponseViewModel>();
        body.Characters.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { CharacterId = StarterRoster.AvatarCharacterId, EquipmentIds = new[] { "e00000001" } });
        body.Equipments.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { EquipmentId = "e00000002", CharacterId = string.Empty, IsLocked = true });

        Then("I expect the player to have been saved once, with that change only");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Equipments.Select(equipment => equipment.CharacterId)
                    .SequenceEqual(new[] { StarterRoster.AvatarCharacterId, string.Empty, string.Empty }))),
            Times.Once());
    }

    [Fact(DisplayName = "Equipment equip should return both characters when a piece goes from one to the other")]
    public async Task Test2()
    {
        Given("a request that gives the avatar's piece to a companion");
        _request.Equipments = [new("e00000001", CompanionId)];

        When("I send it");
        var response = await EquipAsync();

        Then("I expect both characters with what they wear now");
        var body = await response.ReadGameContentAsAsync<CharacterEquipResponseViewModel>();
        body.Characters.Select(character => (character.CharacterId, string.Join(',', character.EquipmentIds))).Should().BeEquivalentTo(
            [(StarterRoster.AvatarCharacterId, "e00000002"), (CompanionId, "e00000001")]);
    }

    [Fact(DisplayName = "Equipment equip should change nothing when the request names no pieces")]
    public async Task Test3()
    {
        Given("a request without pieces");
        _request.Equipments = null;

        When("I send it");
        var response = await EquipAsync();

        Then("I expect no characters and no pieces");
        var body = await response.ReadGameContentAsAsync<CharacterEquipResponseViewModel>();
        body.Characters.Should().BeEmpty();
        body.Equipments.Should().BeEmpty();
    }

    [Theory(DisplayName = "Equipment equip should return bad request when the request names ")]
    [InlineData("a piece the player does not have", "e00000099", "", "EquipmentNotFound", "The player does not have this piece of equipment.")]
    [InlineData("a piece without an id", null, "", "EquipmentNotFound", "The player does not have this piece of equipment.")]
    [InlineData("a character the player does not have", "e00000001", "c00000099", "CharacterNotFound", "The player does not have this character.")]
    public async Task Test4(string _, string? equipmentId, string characterId, string expectedError, string expectedDetail)
    {
        Given("the request");
        _request.Equipments = [new(equipmentId, characterId)];

        When("I send it");
        var response = await EquipAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedDetail);
    }

    #region Helpers

    private Task<HttpResponseMessage> EquipAsync() =>
        _httpClient.PostGameAsync("/api/equipment/equip", _request, Defaults.PlayerId);

    #endregion
}
