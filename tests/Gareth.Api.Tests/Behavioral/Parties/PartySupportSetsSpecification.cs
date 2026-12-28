using Gareth.Api.Tests.TestModels.Parties;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Parties;

public class PartySupportSetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly TestPartySupportSetsRequestViewModel _request = new()
    {
        SupportParty = new TestSupportPartyRequestViewModel
        {
            Slots =
            [
                new TestSupportPartySlotRequestViewModel { Attribute = 1, CharacterId = "c00000002", Score = 25 },
                new TestSupportPartySlotRequestViewModel { Attribute = 4, CharacterId = string.Empty, Score = 0 },
                new TestSupportPartySlotRequestViewModel { Attribute = 12, CharacterId = "c00000002", Score = 25 },
                null,
                new TestSupportPartySlotRequestViewModel(),
            ],
        },
        Hdr = Defaults.Hdr,
    };

    private readonly PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public PartySupportSetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        webApplicationFactory.Mock<IMasterDataProvider>();

        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Party support sets should replace the sent attributes and ignore unknown attributes and empty characters")]
    public async Task Test1()
    {
        When("I set the earth ally, clear the fire ally, and send an unknown attribute");
        var response = await SetSupportAsync();

        Then("I expect the companion for earth and the avatar for every other attribute");
        var expected = ExpectedViewModels.StarterSupportParty().Slots.ToList();
        expected[0] = new TestSupportPartySlotViewModel { Attribute = 1, CharacterId = "c00000002", Score = 25 };
        await response.ShouldBeOkWithGameResponseAsync(new TestPartySupportSetsResponseViewModel
        {
            Code = 0,
            UpdatedSupportParty = new TestSupportPartyViewModel { Slots = expected },
        });
    }

    [Fact(DisplayName = "Party support sets should save the merged support party")]
    public async Task Test2()
    {
        When("I set the earth ally");
        await SetSupportAsync();

        Then("I expect the player to have been saved with nine support slots and the companion for earth");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.SupportSlots!.Count == 9
                && player.SupportSlots[0].CharacterId == "c00000002"
                && player.SupportSlots[0].Score == 25)),
            Times.Once());
    }

    [Fact(DisplayName = "Party support sets should keep the support party when the client sends none")]
    public async Task Test3()
    {
        Given("the client sends no support party");
        _request.SupportParty = null;

        When("I set the support party");
        var response = await SetSupportAsync();

        Then("I expect the starter support party");
        await response.ShouldBeOkWithGameResponseAsync(new TestPartySupportSetsResponseViewModel
        {
            Code = 0,
            UpdatedSupportParty = ExpectedViewModels.StarterSupportParty(),
        });
    }

    [Fact(DisplayName = "Party support sets should keep the support party when the client sends no slots")]
    public async Task Test4()
    {
        Given("the client sends a support party without slots");
        _request.SupportParty = new TestSupportPartyRequestViewModel();

        When("I set the support party");
        var response = await SetSupportAsync();

        Then("I expect the starter support party");
        await response.ShouldBeOkWithGameResponseAsync(new TestPartySupportSetsResponseViewModel
        {
            Code = 0,
            UpdatedSupportParty = ExpectedViewModels.StarterSupportParty(),
        });
    }

    #region Helpers

    private Task<HttpResponseMessage> SetSupportAsync() =>
        _httpClient.PostGameAsync("/api/party/support/sets", _request, Defaults.PlayerId);

    #endregion
}
