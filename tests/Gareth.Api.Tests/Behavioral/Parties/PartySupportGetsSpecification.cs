using Gareth.Api.Parties;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Parties;

public class PartySupportGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public PartySupportGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();

        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Party support gets should return the avatar for all nine attributes when the player has stored no support party")]
    public async Task Test1()
    {
        When("I get the support party");
        var response = await _httpClient.PostGameAsync("/api/party/support/gets", new TestUserGetsRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the starter support party");
        await response.ShouldBeOkWithGameResponseAsync(new PartySupportGetsResponseViewModel(0, ExpectedViewModels.StarterSupportParty()));
    }

    [Fact(DisplayName = "Party support gets should return the support party the player stored")]
    public async Task Test2()
    {
        Given("the player stored only an earth ally");
        _player = _player! with { SupportSlots = [new SupportPartySlotDataModel { Attribute = 1, CharacterId = "c00000002", Score = 5 }] };

        When("I get the support party");
        var response = await _httpClient.PostGameAsync("/api/party/support/gets", new TestUserGetsRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the stored earth ally only");
        await response.ShouldBeOkWithGameResponseAsync(new PartySupportGetsResponseViewModel(
            0,
            new SupportPartyStructViewModel([new SupportPartySlotStructViewModel(1, "c00000002", 5)])));
    }

    [Fact(DisplayName = "Party support gets should send each ally's power worked out from the game's stats")]
    public async Task Test3()
    {
        Given("the player stored only an earth ally, whose stored score is stale and who has 2,500 HP in the game data");
        _player = _player! with { SupportSlots = [new SupportPartySlotDataModel { Attribute = 1, CharacterId = "c00000002", Score = 5 }] };
        _masterDataProviderMock.SetUpPower(TestPowerMasterData.CompanionMasterCharacterId, 2500);

        When("I get the support party");
        var response = await _httpClient.PostGameAsync("/api/party/support/gets", new TestUserGetsRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the earth ally to show 2,500 power");
        await response.ShouldBeOkWithGameResponseAsync(new PartySupportGetsResponseViewModel(
            0,
            new SupportPartyStructViewModel([new SupportPartySlotStructViewModel(1, "c00000002", 2500)])));
    }
}
