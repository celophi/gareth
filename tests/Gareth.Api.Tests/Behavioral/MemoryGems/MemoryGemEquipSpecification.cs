using Gareth.Api.Protocol;
using Gareth.Api.MemoryGems;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Characters;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;
using static Gareth.Api.Tests.Common.TestMemoryGemMasterData;

namespace Gareth.Api.Tests.Behavioral.MemoryGems;

public class MemoryGemEquipSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string Avatar = StarterRoster.AvatarCharacterId;
    private const string Companion = StarterRoster.CompanionCharacterId;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        MemoryGems =
        [
            Gem("m00000001", EpisodeGemId),
            Gem("m00000002", SelfOnlyGemId, 26, 2, 1),
            Gem("m00000003", OtherEpisodeGemId),
        ],
        MemoryGemSequence = 3,
        Points = [Balance(LucreId, 1_000)],
    };

    private readonly TestMemoryGemEquipRequestViewModel _request = new()
    {
        Characters = [new(StarterRoster.AvatarCharacterId, "m00000001")],
        MemoryGems = [new("m00000001", StarterRoster.AvatarCharacterId)],
        Hdr = Defaults.Hdr,
    };

    public MemoryGemEquipSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback((PlayerDataModel saved) => _player = saved)
            .ReturnsAsync(PlayerSave.Saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpMemoryGems();
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 3, 0));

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

    [Fact(DisplayName = "Memory gem equip should put the gem on the character, save both links, and return the changed character and gem")]
    public async Task Test1()
    {
        When("I put the first gem on the avatar");
        var response = await EquipAsync();

        Then("I expect the avatar wearing it, and the gem naming the avatar");
        var body = await response.ReadGameContentAsAsync<MemoryGemEquipResponseViewModel>();
        body.Characters.Should().ContainSingle().Which.MemoryGemId.Should().Be("m00000001");
        body.Characters[0].CharacterId.Should().Be(Avatar);
        body.MemoryGems.Should().Equal(
            new MemoryGemStructViewModel("m00000001", EpisodeGemId, 0, 1, 0, Avatar, false, Defaults.RegisteredAtGameTime));
        _player.MemoryGems[0].CharacterId.Should().Be(Avatar);
    }

    [Fact(DisplayName = "Memory gem equip should take the old gem off the character when it is given another")]
    public async Task Test2()
    {
        Given("the avatar wearing the first gem");
        _player = _player with { MemoryGems = [_player.MemoryGems[0] with { CharacterId = Avatar }, .. _player.MemoryGems.Skip(1)] };
        _request.Characters = [new(Avatar, "m00000003")];
        _request.MemoryGems = [new("m00000003", Avatar)];

        When("I give the avatar the third gem");
        var response = await EquipAsync();

        Then("I expect the first gem free and the third on the avatar, both returned");
        var body = await response.ReadGameContentAsAsync<MemoryGemEquipResponseViewModel>();
        body.MemoryGems.Select(gem => (gem.MemoryGemId, gem.CharacterId)).Should().BeEquivalentTo([("m00000001", string.Empty), ("m00000003", Avatar)]);
        body.Characters.Should().ContainSingle().Which.MemoryGemId.Should().Be("m00000003");
    }

    [Fact(DisplayName = "Memory gem equip should move a gem from one character to another, and return both characters")]
    public async Task Test3()
    {
        Given("the avatar wearing the first gem");
        _player = _player with { MemoryGems = [_player.MemoryGems[0] with { CharacterId = Avatar }, .. _player.MemoryGems.Skip(1)] };
        _request.Characters = [new(Avatar, string.Empty), new(Companion, "m00000001")];
        _request.MemoryGems = [new("m00000001", Companion)];

        When("I move it to the companion");
        var response = await EquipAsync();

        Then("I expect the avatar with no gem and the companion with it");
        var body = await response.ReadGameContentAsAsync<MemoryGemEquipResponseViewModel>();
        body.Characters.Select(character => (character.CharacterId, character.MemoryGemId))
            .Should().BeEquivalentTo([(Avatar, string.Empty), (Companion, "m00000001")]);
        _player.MemoryGems[0].CharacterId.Should().Be(Companion);
    }

    [Fact(DisplayName = "Memory gem equip should take a gem off when the character names no gem")]
    public async Task Test4()
    {
        Given("the avatar wearing the first gem");
        _player = _player with { MemoryGems = [_player.MemoryGems[0] with { CharacterId = Avatar }, .. _player.MemoryGems.Skip(1)] };
        _request.Characters = [new(Avatar, string.Empty)];
        _request.MemoryGems = [new("m00000001", string.Empty)];

        When("I take it off");
        var response = await EquipAsync();

        Then("I expect the gem free");
        response.ShouldBeOk();
        _player.MemoryGems[0].CharacterId.Should().BeEmpty();
    }

    [Theory(DisplayName = "Memory gem equip should return bad request and save nothing when the request names ")]
    [InlineData("a gem the player does not have", Avatar, "m00000099", "MemoryGemNotFound", "The player does not have this memory gem.", "The player has no memory gem m00000099.")]
    [InlineData("a character the player does not have", "c00000099", "m00000001", "CharacterNotFound", "The player does not have this character.", null)]
    public async Task Test5(string _, string characterId, string memoryGemId, string expectedError, string expectedTitle, string? expectedDetail)
    {
        Given("the request");
        _request.Characters = [new(characterId, memoryGemId)];
        _request.MemoryGems = [new(memoryGemId, characterId)];

        When("I equip the gem");
        var response = await EquipAsync();

        Then("I expect the following error, and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedTitle, expectedDetail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    #region Helpers

    private Task<HttpResponseMessage> EquipAsync() =>
        _httpClient.PostGameAsync("/api/memorygem/equip", _request, Defaults.PlayerId);

    #endregion
}
