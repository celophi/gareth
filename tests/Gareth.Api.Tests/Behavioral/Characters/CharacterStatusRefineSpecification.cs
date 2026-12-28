using Gareth.Api.Tests.TestModels.Characters;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Characters;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Characters;

public class CharacterStatusRefineSpecification : IClassFixture<WebApplicationFactoryFixture>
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

    public CharacterStatusRefineSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved);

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

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Character status refine should add the serums to the character's totals and send it with the serums left")]
    public async Task Test1()
    {
        When("I give the companion one more Health serum and two Strength serums");
        var response = await _httpClient.PostGameAsync("/api/character/status/refine", _request, Defaults.PlayerId);

        Then("I expect the totals 3 and 2 on the character and the serums left");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestCharacterStatusRefineResponseViewModel>();
        body.Character.StatusItems.Should().Equal(
            new TestItemViewModel { MasterItemId = HealthSerumId, Quantity = 3 },
            new TestItemViewModel { MasterItemId = StrengthSerumId, Quantity = 2 });
        body.Items.Should().Equal(
            new TestItemViewModel { MasterItemId = HealthSerumId, Quantity = 69 },
            new TestItemViewModel { MasterItemId = StrengthSerumId, Quantity = 1 });
        await response.ShouldContainNoNullsAsync();

        Then("I expect the totals saved with the starter");
        _player.StarterCharacters.Single().StatusItems.Select(item => (item.MasterId, item.Quantity))
            .Should().Equal((HealthSerumId, 3), (StrengthSerumId, 2));
    }

    [Theory(DisplayName = "Character status refine should refuse ")]
    [InlineData("more Health serums than the character's ceiling of 65", HealthSerumId, 64, "CharacterStatusLimitReached", "This character cannot take any more of this serum.", "Character c00000002 can take 65 of serum 1120001; it has 2 and is given 64.")]
    [InlineData("an item that is not a serum", CandyId, 1, "CharacterRefineInvalid", "These items cannot be used on this character.", "Item 1010001 is not a stat serum.")]
    [InlineData("no serums", HealthSerumId, 0, "CharacterRefineInvalid", "These items cannot be used on this character.", "Character c00000002 was given no serums.")]
    [InlineData("more serums than the player has", StrengthSerumId, 4, "ItemsInsufficient", "The player does not have enough of these items.", null)]
    public async Task Test2(string _, long masterItemId, int quantity, string code, string title, string? detail)
    {
        Given("a request with those items");
        _request.StatusItems = [new(masterItemId, quantity)];

        When("I use them on the companion");
        var response = await _httpClient.PostGameAsync("/api/character/status/refine", _request, Defaults.PlayerId);

        Then("I expect the following error and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(code, title, detail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }
}
