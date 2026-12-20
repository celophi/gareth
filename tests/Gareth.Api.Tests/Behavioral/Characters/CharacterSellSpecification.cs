using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;
using static Gareth.Api.Tests.Common.TestCharacterGrowthMasterData;

namespace Gareth.Api.Tests.Behavioral.Characters;

public class CharacterSellSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IRandomProvider> _randomProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Characters =
        [
            Character("c00000003", TargetMasterId),
            Character("c00000004", StarFourMasterId, rarity: 4),
            Character("c00000005", OtherMasterId),
            Character("c00000006", OtherMasterId),
        ],
        CharacterSequence = 6,
        Equipments = [new EquipmentDataModel { EquipmentId = "e00000001", MasterEquipmentId = 5001, CharacterId = "c00000003" }],
        Points = [Balance(LucreId, 100)],
    };

    private readonly TestCharacterGrowthRequestViewModel _request = new()
    {
        CharacterIds = ["c00000003", "c00000004"],
        Hdr = Defaults.Hdr,
    };

    public CharacterSellSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

        _randomProviderMock = webApplicationFactory.Mock<IRandomProvider>();
        _randomProviderMock
            .Setup(a => a.NextInt(It.IsAny<int>()))
            .Returns(0);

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

    [Fact(DisplayName = "Character sell should remove the characters, pay lucre by rarity and draw one item per sell lottery")]
    public async Task Test1()
    {
        When("I sell a star three character with a serum lottery and a star four character with a coin lottery");
        var response = await _httpClient.PostGameAsync("/api/character/sell", _request, Defaults.PlayerId);

        Then("I expect the serum, the coin and the new lucre total in the reward");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        var reward = body.GetProperty("reward");
        reward.GetProperty("items").GetRawText().Should().Be($$"""[{"masterItemId":{{SerumId}},"quantity":1}]""");
        reward.GetProperty("points").EnumerateArray()
            .Select(point => (point.GetProperty("masterPointId").GetInt64(), point.GetProperty("quantity").GetInt32()))
            .Should().BeEquivalentTo([(LucreId, 2_000), (RabiCoinId, 1)]);
        body.ShouldContainNoNulls();

        Then("I expect the characters gone, the rewards saved and the sold character's gear taken off");
        _player.Characters.Select(character => character.CharacterId).Should().Equal("c00000005", "c00000006");
        _player.Points.Single(point => point.MasterId == LucreId).Quantity.Should().Be(2_000);
        _player.Items.Single(item => item.MasterId == SerumId).Quantity.Should().Be(1);
        _player.Equipments.Single().CharacterId.Should().BeEmpty();
    }

    [Fact(DisplayName = "Character sell should draw by the lottery's weights")]
    public async Task Test2()
    {
        Given("a roll that lands past the first 2,000 weight");
        _randomProviderMock.Setup(a => a.NextInt(10_000)).Returns(2_000);
        _request.CharacterIds = ["c00000003"];

        When("I sell the star three character");
        await _httpClient.PostGameAsync("/api/character/sell", _request, Defaults.PlayerId);

        Then("I expect the second serum");
        _player.Items.Single().MasterId.Should().Be(1120002);
    }

    [Theory(DisplayName = "Character sell should refuse ")]
    [InlineData("more than three characters", new[] { "c00000003", "c00000004", "c00000005", "c00000006" }, "CharacterSelectionTooLarge", "Too many characters were chosen at once.", "4 characters were chosen; at most 3 can be sold at once.")]
    [InlineData("a starting character", new[] { "c00000001" }, "CharacterNotRemovable", "This character cannot be sold or used up.", "Character c00000001 is one of the starting characters.")]
    [InlineData("a character the player does not have", new[] { "c00000099" }, "CharacterNotFound", "The player does not have this character.", null)]
    public async Task Test3(string _, string[] characterIds, string code, string title, string? detail)
    {
        Given("a request with those characters");
        _request.CharacterIds = [.. characterIds];

        When("I sell them");
        var response = await _httpClient.PostGameAsync("/api/character/sell", _request, Defaults.PlayerId);

        Then("I expect the following error and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(code, title, detail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Character sell should refuse a character that is in a party")]
    public async Task Test4()
    {
        Given("the star four character is in a party");
        _player = _player with { Parties = [new PartyDataModel { PartyId = 1, Slots = [new PartySlotDataModel { MainCharacterId = "c00000004" }] }] };

        When("I sell it");
        var response = await _httpClient.PostGameAsync("/api/character/sell", _request, Defaults.PlayerId);

        Then("I expect an in-party refusal");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CharacterInParty", "The character is in a party. Take it out of every party first.", "Character c00000004 is in a party.");
    }
}
