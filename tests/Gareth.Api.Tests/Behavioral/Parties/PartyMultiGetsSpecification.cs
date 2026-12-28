using Gareth.Api.Tests.TestModels.Parties;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Parties;

public class PartyMultiGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public PartyMultiGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();

        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Party multi gets should return five co-op parties led by the avatar when the player has stored none")]
    public async Task Test1()
    {
        When("I get the co-op parties");
        var response = await GetMultiPartiesAsync();

        Then("I expect the five starter co-op parties");
        await response.ShouldBeOkWithGameResponseAsync(new TestPartyMultiGetsResponseViewModel
        {
            Code = 0,
            MultiParties = ExpectedViewModels.StarterMultiParties(),
        });
    }

    [Fact(DisplayName = "Party multi gets should return the co-op parties the player stored")]
    public async Task Test2()
    {
        Given("the player stored co-op party one with the companion");
        _player = _player! with
        {
            MultiParties = [new MultiPartyDataModel { PartyId = 1, Slots = [new MultiPartySlotDataModel { CharacterId = "c00000002", Score = 12 }], Score = 12 }],
        };

        When("I get the co-op parties");
        var response = await GetMultiPartiesAsync();

        Then("I expect the stored party only");
        var body = await response.ReadGameContentAsAsync<TestPartyMultiGetsResponseViewModel>();
        body.MultiParties.Should().ContainSingle().Which.Slots.Single().CharacterId.Should().Be("c00000002");
    }

    [Fact(DisplayName = "Party multi gets should send each character's power worked out from the game's stats")]
    public async Task Test3()
    {
        Given("the player stored co-op party one with the companion, whose stored score is stale and who has 2,500 HP in the game data");
        _player = _player! with
        {
            MultiParties = [new MultiPartyDataModel { PartyId = 1, Slots = [new MultiPartySlotDataModel { CharacterId = "c00000002", Score = 12 }], Score = 12 }],
        };
        _masterDataProviderMock.SetUpPower(TestPowerMasterData.CompanionMasterCharacterId, 2500);

        When("I get the co-op parties");
        var response = await GetMultiPartiesAsync();

        Then("I expect the companion and the party to show 2,500 power");
        await response.ShouldBeOkWithGameResponseAsync(new TestPartyMultiGetsResponseViewModel
        {
            Code = 0,
            MultiParties =
            [
                new TestMultiPartyViewModel
                {
                    PartyId = 1,
                    Slots = [new TestMultiPartySlotViewModel { CharacterId = "c00000002", Score = 2500 }],
                    MasterItemIds = [],
                    MasterUserTitleId = 0,
                    MasterUserTitleIdForEfficacy = 0,
                    Score = 2500,
                },
            ],
        });
    }

    #region Helpers

    private Task<HttpResponseMessage> GetMultiPartiesAsync() =>
        _httpClient.PostGameAsync("/api/party/multi/gets", _request, Defaults.PlayerId);

    #endregion
}
