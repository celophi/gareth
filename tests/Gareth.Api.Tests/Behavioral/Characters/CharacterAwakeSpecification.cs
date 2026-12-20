using Gareth.Domain.Inventories;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;
using static Gareth.Api.Tests.Common.TestCharacterGrowthMasterData;

namespace Gareth.Api.Tests.Behavioral.Characters;

public class CharacterAwakeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long FirstPanelId = 700100;
    private const long SecondPanelId = 700101;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Characters = [Character("c00000003", StarFiveMasterId, rarity: 5, level: 99, limitBreakCount: 6)],
        CharacterSequence = 3,
        ManaBoards = [new ManaBoardDataModel { CharacterId = "c00000003", UnlockedPanelIds = [FirstPanelId, SecondPanelId] }],
        Points = [Balance(LucreId, 400_000)],
        Items = [Balance(AwakeOrbId, 120)],
    };

    private readonly TestCharacterGrowthRequestViewModel _request = new()
    {
        CharacterId = "c00000003",
        Hdr = Defaults.Hdr,
    };

    public CharacterAwakeSpecification(WebApplicationFactoryFixture webApplicationFactory)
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
        _masterDataProviderMock
            .Setup(a => a.ManaBoardPanelsOf(StarFiveMasterId))
            .Returns([new(FirstPanelId, 1, 1, 1, 1, Array.Empty<Balance>()), new(SecondPanelId, 5, 1, 1, 2, Array.Empty<Balance>())]);
        _masterDataProviderMock
            .Setup(a => a.CharacterLevelExpOf(1))
            .Returns([.. Enumerable.Range(0, 100).Select(level => level * 10)]);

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

    [Fact(DisplayName = "Character awake should raise a finished star five character to star six at level 100 for 300,000 lucre and 100 orbs")]
    public async Task Test1()
    {
        When("I awaken the star five character at six limit breaks, level 99, with its whole mana board");
        var response = await _httpClient.PostGameAsync("/api/character/awake", _request, Defaults.PlayerId);

        Then("I expect it sent at star six and level 100 with that level's exp, and the lucre and orbs left");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        var character = body.GetProperty("character");
        character.GetProperty("rarity").GetInt32().Should().Be(6);
        character.GetProperty("level").GetInt32().Should().Be(100);
        character.GetProperty("exp").GetInt32().Should().Be(990);
        body.GetProperty("point").GetProperty("quantity").GetInt32().Should().Be(100_000);
        body.GetProperty("item").GetRawText().Should().Be($$"""{"masterItemId":{{AwakeOrbId}},"quantity":20}""");
        body.ShouldContainNoNulls();

        Then("I expect the rarity, level and the payment saved");
        _player.Characters.Single().Should().Match<CharacterDataModel>(c => c.Rarity == 6 && c.Level == 100 && c.Exp == 990);
        _player.Items.Single().Quantity.Should().Be(20);
    }

    [Theory(DisplayName = "Character awake should refuse a character that ")]
    [InlineData("has five limit breaks", 5, 5, 99, true, "Character c00000003 is ★5, limit broken 5 times, at level 99 of 95, with 2 of 2 mana board panels.")]
    [InlineData("is below its level cap", 5, 6, 98, true, "Character c00000003 is ★5, limit broken 6 times, at level 98 of 99, with 2 of 2 mana board panels.")]
    [InlineData("has a mana board panel locked", 5, 6, 99, false, "Character c00000003 is ★5, limit broken 6 times, at level 99 of 99, with 1 of 2 mana board panels.")]
    [InlineData("is star four", 4, 6, 99, true, "Character c00000003 is ★4, limit broken 6 times, at level 99 of 94, with 2 of 2 mana board panels.")]
    public async Task Test2(string _, int rarity, int limitBreakCount, int level, bool isBoardComplete, string detail)
    {
        Given("the character in that state");
        _player = _player with
        {
            Characters = [Character("c00000003", StarFiveMasterId, rarity, level, limitBreakCount)],
            ManaBoards = [new ManaBoardDataModel { CharacterId = "c00000003", UnlockedPanelIds = isBoardComplete ? [FirstPanelId, SecondPanelId] : [FirstPanelId] }],
        };

        When("I awaken it");
        var response = await _httpClient.PostGameAsync("/api/character/awake", _request, Defaults.PlayerId);

        Then("I expect the following error and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("CharacterAwakeUnavailable", "This character cannot be awakened now.", detail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Character awake should refuse when the player has too few orbs")]
    public async Task Test3()
    {
        Given("99 orbs");
        _player = _player with { Items = [Balance(AwakeOrbId, 99)] };

        When("I awaken the character");
        var response = await _httpClient.PostGameAsync("/api/character/awake", _request, Defaults.PlayerId);

        Then("I expect an items refusal");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("ItemsInsufficient", "The player does not have enough of these items.");
    }
}
