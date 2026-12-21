using Gareth.Api.Parties;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Parties;

public class PartySupportSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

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

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public PartySupportSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);

        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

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

    [Fact(DisplayName = "Party support gets should return the avatar for all nine attributes when the player has stored no support party")]
    public async Task Test1()
    {
        When("I get the support party");
        var response = await _httpClient.PostGameAsync("/api/party/support/gets", new TestUserGetsRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the starter support party");
        await response.ShouldBeOkWithGameResponseAsync(new PartySupportGetsResponseViewModel(0, ExpectedViewModels.StarterSupportParty()));
    }

    [Fact(DisplayName = "Party support sets should replace the sent attributes and ignore unknown attributes and empty characters")]
    public async Task Test2()
    {
        When("I set the earth ally, clear the fire ally, and send an unknown attribute");
        var response = await SetSupportAsync();

        Then("I expect the companion for earth and the avatar for every other attribute");
        var expected = ExpectedViewModels.StarterSupportParty().Slots.ToList();
        expected[0] = new SupportPartySlotStructViewModel(1, "c00000002", 25);
        await response.ShouldBeOkWithGameResponseAsync(new PartySupportSetsResponseViewModel(0, new SupportPartyStructViewModel(expected)));
    }

    [Fact(DisplayName = "Party support sets should save the merged support party")]
    public async Task Test3()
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

    [Fact(DisplayName = "Party support gets should return the support party the player stored")]
    public async Task Test4()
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

    [Fact(DisplayName = "Party support sets should keep the support party when the client sends none")]
    public async Task Test5()
    {
        Given("the client sends no support party");
        _request.SupportParty = null;

        When("I set the support party");
        var response = await SetSupportAsync();

        Then("I expect the starter support party");
        await response.ShouldBeOkWithGameResponseAsync(new PartySupportSetsResponseViewModel(0, ExpectedViewModels.StarterSupportParty()));
    }

    [Fact(DisplayName = "Party support sets should keep the support party when the client sends no slots")]
    public async Task Test6()
    {
        Given("the client sends a support party without slots");
        _request.SupportParty = new TestSupportPartyRequestViewModel();

        When("I set the support party");
        var response = await SetSupportAsync();

        Then("I expect the starter support party");
        await response.ShouldBeOkWithGameResponseAsync(new PartySupportSetsResponseViewModel(0, ExpectedViewModels.StarterSupportParty()));
    }

    #region Helpers

    private Task<HttpResponseMessage> SetSupportAsync() =>
        _httpClient.PostGameAsync("/api/party/support/sets", _request, Defaults.PlayerId);

    #endregion
}
