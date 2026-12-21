using Gareth.Domain.Characters;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Characters;

public class CharacterRefineSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long SmallTomeId = 1020001;
    private const long MediumTomeId = 1020002;
    private const long HealthSerumId = 1120001;
    private const long StrengthSerumId = 1120003;
    private const long CandyId = 1010001;
    private const long StatusWaterLimitId = 610107000003;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Items =
        [
            new() { MasterId = SmallTomeId, Quantity = 5 },
            new() { MasterId = MediumTomeId, Quantity = 1 },
            new() { MasterId = HealthSerumId, Quantity = 70 },
            new() { MasterId = StrengthSerumId, Quantity = 3 },
            new() { MasterId = CandyId, Quantity = 1 },
        ],
        StarterCharacters = [new CharacterDataModel { CharacterId = StarterRoster.CompanionCharacterId, Level = 1, Exp = 0, StatusItems = [new() { MasterId = HealthSerumId, Quantity = 2 }] }],
    };

    private readonly TestCharacterRefineRequestViewModel _request = new()
    {
        CharacterId = StarterRoster.CompanionCharacterId,
        Items = [new(SmallTomeId, 3), new(MediumTomeId, 1)],
        StatusItems = [new(HealthSerumId, 1), new(StrengthSerumId, 2)],
        Hdr = Defaults.Hdr,
    };

    public CharacterRefineSpecification(WebApplicationFactoryFixture webApplicationFactory)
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
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 3, 3201000021, 1, StatusWaterLimitId));
        _masterDataProviderMock
            .Setup(a => a.CharacterLevelExpOf(1))
            .Returns([0, 10, 25, 45, 70, 100]);
        _masterDataProviderMock
            .Setup(a => a.CharacterExpItemValueOf(It.IsAny<long>()))
            .Returns((long masterItemId) => masterItemId switch
            {
                SmallTomeId => 10,
                MediumTomeId => 50,
                _ => 0,
            });
        _masterDataProviderMock
            .Setup(a => a.FindStatusWaterItem(It.IsAny<long>()))
            .Returns((long masterItemId) => masterItemId switch
            {
                HealthSerumId => new StatusWaterItemMasterInfo(HealthSerumId, 1, 10),
                StrengthSerumId => new StatusWaterItemMasterInfo(StrengthSerumId, 3, 5),
                _ => null,
            });
        _masterDataProviderMock
            .Setup(a => a.StatusWaterLimitOf(StatusWaterLimitId))
            .Returns([650, 50, 300, 250, 300, 250, 30]);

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

    [Fact(DisplayName = "Character refine should level a character up with the tomes and send it with the tomes left")]
    public async Task Test1()
    {
        When("I use three small tomes and one medium tome, 80 exp, on the companion");
        var response = await _httpClient.PostGameAsync("/api/character/refine", _request, Defaults.PlayerId);

        Then("I expect the companion at level 5 with 80 exp, the tomes left and a normal success");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        var character = body.GetProperty("character");
        character.GetProperty("characterId").GetString().Should().Be(StarterRoster.CompanionCharacterId);
        character.GetProperty("level").GetInt32().Should().Be(5);
        character.GetProperty("exp").GetInt32().Should().Be(80);
        body.GetProperty("items").GetRawText().Should().Be(
            $$"""[{"masterItemId":{{SmallTomeId}},"quantity":2},{"masterItemId":{{MediumTomeId}},"quantity":0}]""");
        body.GetProperty("successStatus").GetInt32().Should().Be(0);
        body.ShouldContainNoNulls();

        Then("I expect the growth and the tomes saved");
        _player.StarterCharacters.Single().Should().Match<CharacterDataModel>(starter => starter.Level == 5 && starter.Exp == 80);
        _player.Items.Single(item => item.MasterId == SmallTomeId).Quantity.Should().Be(2);
    }

    [Theory(DisplayName = "Character refine should refuse ")]
    [InlineData("an item that is not a tome", CandyId, 1, "CharacterRefineInvalid", "These items cannot be used on this character.", "Item 1010001 is not an experience tome.")]
    [InlineData("more tomes than the player has", SmallTomeId, 6, "ItemsInsufficient", "The player does not have enough of these items.", null)]
    [InlineData("no tomes", SmallTomeId, 0, "CharacterRefineInvalid", "These items cannot be used on this character.", "Character c00000002 was given no tomes.")]
    public async Task Test2(string _, long masterItemId, int quantity, string code, string title, string? detail)
    {
        Given("a request with those items");
        _request.Items = [new(masterItemId, quantity)];

        When("I use them on the companion");
        var response = await _httpClient.PostGameAsync("/api/character/refine", _request, Defaults.PlayerId);

        Then("I expect the following error and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(code, title, detail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Character status refine should add the serums to the character's totals and send it with the serums left")]
    public async Task Test3()
    {
        When("I give the companion one more Health serum and two Strength serums");
        var response = await _httpClient.PostGameAsync("/api/character/status/refine", _request, Defaults.PlayerId);

        Then("I expect the totals 3 and 2 on the character and the serums left");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("character").GetProperty("statusItems").GetRawText().Should().Be(
            $$"""[{"masterItemId":{{HealthSerumId}},"quantity":3},{"masterItemId":{{StrengthSerumId}},"quantity":2}]""");
        body.GetProperty("items").GetRawText().Should().Be(
            $$"""[{"masterItemId":{{HealthSerumId}},"quantity":69},{"masterItemId":{{StrengthSerumId}},"quantity":1}]""");
        body.ShouldContainNoNulls();

        Then("I expect the totals saved with the starter");
        _player.StarterCharacters.Single().StatusItems.Select(item => (item.MasterId, item.Quantity))
            .Should().Equal((HealthSerumId, 3), (StrengthSerumId, 2));
    }

    [Theory(DisplayName = "Character status refine should refuse ")]
    [InlineData("more Health serums than the character's ceiling of 65", HealthSerumId, 64, "CharacterStatusLimitReached", "This character cannot take any more of this serum.", "Character c00000002 can take 65 of serum 1120001; it has 2 and is given 64.")]
    [InlineData("an item that is not a serum", CandyId, 1, "CharacterRefineInvalid", "These items cannot be used on this character.", "Item 1010001 is not a stat serum.")]
    [InlineData("no serums", HealthSerumId, 0, "CharacterRefineInvalid", "These items cannot be used on this character.", "Character c00000002 was given no serums.")]
    [InlineData("more serums than the player has", StrengthSerumId, 4, "ItemsInsufficient", "The player does not have enough of these items.", null)]
    public async Task Test4(string _, long masterItemId, int quantity, string code, string title, string? detail)
    {
        Given("a request with those items");
        _request.StatusItems = [new(masterItemId, quantity)];

        When("I use them on the companion");
        var response = await _httpClient.PostGameAsync("/api/character/status/refine", _request, Defaults.PlayerId);

        Then("I expect the following error and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(code, title, detail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Character refine should grow a drawn character and keep its growth on the character")]
    public async Task Test5()
    {
        Given("a drawn character at level 1");
        _player = _player with { Characters = [new CharacterDataModel { CharacterId = "c00000003", MasterCharacterId = 600200001001, Rarity = 4 }] };
        _request.CharacterId = "c00000003";

        When("I use the tomes on it");
        await _httpClient.PostGameAsync("/api/character/refine", _request, Defaults.PlayerId);

        Then("I expect it saved at level 5 with 80 exp");
        _player.Characters.Single().Should().Match<CharacterDataModel>(character => character.Level == 5 && character.Exp == 80);
    }
}
