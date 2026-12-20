using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;
using static Gareth.Api.Tests.Common.TestCharacterGrowthMasterData;

namespace Gareth.Api.Tests.Behavioral.Characters;

public class CharacterEvolveSpecification : IClassFixture<WebApplicationFactoryFixture>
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
        Characters =
        [
            Character("c00000003", TargetMasterId, level: 50, limitBreakCount: 2) with { Exp = 490 },
            Character("c00000004", TargetMasterId),
            Character("c00000005", OtherMasterId),
            Character("c00000006", OtherMasterId),
            Character("c00000007", StarFourMasterId, rarity: 4),
            Character("c00000008", AnyAttributeMaterialMasterId),
            Character("c00000009", StarFiveMasterId, rarity: 5, level: 75),
        ],
        CharacterSequence = 9,
        Points = [Balance(LucreId, 20_000)],
    };

    private readonly TestCharacterGrowthRequestViewModel _request = new()
    {
        CharacterId = "c00000003",
        CharacterIds = ["c00000004", "c00000005", "c00000006"],
        Hdr = Defaults.Hdr,
    };

    public CharacterEvolveSpecification(WebApplicationFactoryFixture webApplicationFactory)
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
        _masterDataProviderMock.SetUpCharacterGrowth();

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

    [Fact(DisplayName = "Character evolve should use up three star three characters, raise the rarity and keep the level and limit breaks")]
    public async Task Test1()
    {
        When("I evolve the level 50 star three character with three other star three characters");
        var response = await _httpClient.PostGameAsync("/api/character/evolve", _request, Defaults.PlayerId);

        Then("I expect it sent at star four, level 50, two limit breaks, with 5,000 lucre left");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        var character = body.GetProperty("character");
        character.GetProperty("rarity").GetInt32().Should().Be(4);
        character.GetProperty("level").GetInt32().Should().Be(50);
        character.GetProperty("exp").GetInt32().Should().Be(490);
        character.GetProperty("limitBreakCount").GetInt32().Should().Be(2);
        body.GetProperty("point").GetProperty("quantity").GetInt32().Should().Be(5_000);
        body.ShouldContainNoNulls();

        Then("I expect the materials gone and the new rarity saved");
        _player.Characters.Select(c => c.CharacterId).Should().Equal("c00000003", "c00000007", "c00000008", "c00000009");
        _player.Characters[0].Rarity.Should().Be(4);
    }

    [Theory(DisplayName = "Character evolve should refuse ")]
    [InlineData("a character below its rarity's level cap", "c00000004", new[] { "c00000003", "c00000005", "c00000006" }, "CharacterEvolveUnavailable", "This character cannot be evolved now.", "Character c00000004 is ★3 at level 1; it evolves at level 50 below ★5.")]
    [InlineData("a character at the highest rarity", "c00000009", new[] { "c00000004" }, "CharacterEvolveUnavailable", "This character cannot be evolved now.", "Character c00000009 is ★5 at level 75; it evolves at level 75 below ★5.")]
    [InlineData("a limit break material", "c00000008", new[] { "c00000004" }, "CharacterEvolveUnavailable", "This character cannot be evolved now.", "Character c00000008 is ★3 at level 1; it evolves at level 50 below ★5.")]
    [InlineData("two materials for a star three", "c00000003", new[] { "c00000004", "c00000005" }, "CharacterMaterialsInvalid", "These characters cannot be used this way.", "Character c00000003 needs 3 characters to evolve; 2 were given.")]
    [InlineData("a material of another rarity", "c00000003", new[] { "c00000004", "c00000005", "c00000007" }, "CharacterMaterialsInvalid", "These characters cannot be used this way.", "Character c00000007 (600210401001, ★4) cannot evolve a ★3 character.")]
    [InlineData("a limit break material as a material", "c00000003", new[] { "c00000004", "c00000005", "c00000008" }, "CharacterMaterialsInvalid", "These characters cannot be used this way.", "Character c00000008 (600270019001, ★3) cannot evolve a ★3 character.")]
    public async Task Test2(string _, string characterId, string[] materialIds, string code, string title, string detail)
    {
        Given("a request with those characters");
        _request.CharacterId = characterId;
        _request.CharacterIds = [.. materialIds];

        When("I evolve");
        var response = await _httpClient.PostGameAsync("/api/character/evolve", _request, Defaults.PlayerId);

        Then("I expect the following error and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(code, title, detail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Character evolve should refuse when the player cannot pay the lucre")]
    public async Task Test3()
    {
        Given("only 14,999 lucre");
        _player = _player with { Points = [Balance(LucreId, 14_999)] };

        When("I evolve with three materials");
        var response = await _httpClient.PostGameAsync("/api/character/evolve", _request, Defaults.PlayerId);

        Then("I expect a lucre refusal");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("LucreInsufficient", "The player does not have enough lucre.");
    }
}
