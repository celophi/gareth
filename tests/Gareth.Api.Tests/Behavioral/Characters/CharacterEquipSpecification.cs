using Gareth.Api.Tests.TestModels.Characters;
using Gareth.Domain.Characters;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Characters;

public class CharacterEquipSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long MenosSeriesId = 3002000001;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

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

    private readonly TestCharacterEquipRequestViewModel _request = new()
    {
        CharacterId = StarterRoster.AvatarCharacterId,
        EquipmentIds = ["e00000002", "e00000003"],
        Hdr = Defaults.Hdr,
    };

    public CharacterEquipSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Character equip should put on the pieces in the list and take off the others when the character already wears some")]
    public async Task Test1()
    {
        When("I swap the avatar's helmet for another");
        var response = await EquipAsync();

        Then("I expect the avatar with its new pieces, and only the two helmets as changed");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestCharacterEquipResponseViewModel>();
        body.Characters.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { CharacterId = StarterRoster.AvatarCharacterId, EquipmentIds = new[] { "e00000002", "e00000003" } });
        WearersOf(body).Should().Equal(("e00000001", string.Empty), ("e00000003", StarterRoster.AvatarCharacterId));
        body.Missions.Should().BeEmpty();

        Then("I expect the player to have been saved with who wears what");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Equipments.Select(equipment => equipment.CharacterId)
                    .SequenceEqual(new[] { string.Empty, StarterRoster.AvatarCharacterId, StarterRoster.AvatarCharacterId }))),
            Times.Once());
    }

    [Fact(DisplayName = "Character equip should move a piece and return both characters when another character wears it")]
    public async Task Test2()
    {
        Given("the companion takes the avatar's helmet");
        _request.CharacterId = StarterRoster.SecondCompanionCharacterId;
        _request.EquipmentIds = ["e00000001"];

        When("I equip it");
        var response = await EquipAsync();

        Then("I expect the avatar without the helmet, and the companion with it");
        var body = await response.ReadGameContentAsAsync<TestCharacterEquipResponseViewModel>();
        body.Characters.Should().BeEquivalentTo([
            new { CharacterId = StarterRoster.AvatarCharacterId, EquipmentIds = new[] { "e00000002" } },
            new { CharacterId = StarterRoster.SecondCompanionCharacterId, EquipmentIds = new[] { "e00000001" } },
        ]);
        WearersOf(body).Should().Equal(("e00000001", StarterRoster.SecondCompanionCharacterId));
    }

    [Theory(DisplayName = "Character equip should take off everything when the list is ")]
    [InlineData("empty", false)]
    [InlineData("missing", true)]
    public async Task Test3(string _, bool isMissing)
    {
        Given("no pieces");
        _request.EquipmentIds = isMissing ? null : [];

        When("I equip the avatar");
        var response = await EquipAsync();

        Then("I expect the avatar to wear nothing");
        var body = await response.ReadGameContentAsAsync<TestCharacterEquipResponseViewModel>();
        body.Characters.Should().ContainSingle().Which.EquipmentIds.Should().BeEmpty();
        WearersOf(body).Should().Equal(("e00000001", string.Empty), ("e00000002", string.Empty));
    }

    [Theory(DisplayName = "Character equip should return bad request and save nothing when the player does not have the ")]
    [InlineData("character", "c00000099", "e00000001", "CharacterNotFound", "The player does not have this character.")]
    [InlineData("character, because none is named", null, "e00000001", "CharacterNotFound", "The player does not have this character.")]
    [InlineData("piece", StarterRoster.AvatarCharacterId, "e00000099", "EquipmentNotFound", "The player does not have this piece of equipment.")]
    public async Task Test4(string _, string? characterId, string equipmentId, string expectedError, string expectedMessage)
    {
        Given("a request with it");
        _request.CharacterId = characterId;
        _request.EquipmentIds = [equipmentId];

        When("I equip");
        var response = await EquipAsync();

        Then("I expect the following error and no save");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedMessage);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Character equip should measure the gear set missions and send their new progress")]
    public async Task Test5()
    {
        Given("an armor set mission and a third armor piece of the avatar's series");
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.EquipmentSeries);
        _masterDataProviderMock.Setup(a => a.FindEquipment(It.IsAny<long>()))
            .Returns((long id) => new EquipmentMasterInfo(id, (int)(id / 100 % 10)) { MasterEquipmentSeriesId = MenosSeriesId });
        _player.Equipments.Add(new() { EquipmentId = "e00000004", MasterEquipmentId = 3001001301 });
        _request.EquipmentIds = ["e00000001", "e00000002", "e00000004"];

        When("I equip the avatar with the whole set");
        var response = await EquipAsync();

        Then("I expect the mission at one ally with a set");
        var reply = await response.ReadGameContentAsAsync<TestCharacterEquipResponseViewModel>();
        reply.Missions.ShouldReportCountedMission(1);
    }

    #region Helpers

    private Task<HttpResponseMessage> EquipAsync() =>
        _httpClient.PostGameAsync("/api/character/equip", _request, Defaults.PlayerId);

    private static IEnumerable<(string EquipmentId, string CharacterId)> WearersOf(TestCharacterEquipResponseViewModel body) =>
        body.Equipments.Select(equipment => (equipment.EquipmentId, equipment.CharacterId));

    #endregion
}
