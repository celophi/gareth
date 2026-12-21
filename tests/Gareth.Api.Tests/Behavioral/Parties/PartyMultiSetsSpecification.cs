using Gareth.Api.Parties;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Parties;

public class PartyMultiSetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private readonly TestPartyMultiSetsRequestViewModel _request = new()
    {
        PartyId = 2,
        MultiParties =
        [
            new TestMultiPartyRequestViewModel
            {
                PartyId = 2,
                Slots =
                [
                    new TestMultiPartySlotRequestViewModel { CharacterId = "c00000001", Score = 10 },
                    new TestMultiPartySlotRequestViewModel { CharacterId = "c00000002", Score = 20 },
                    new TestMultiPartySlotRequestViewModel { CharacterId = string.Empty, Score = 0 },
                ],
                MasterItemIds = [41],
                MasterUserTitleId = 7,
                MasterUserTitleIdForEfficacy = 8,
                Score = 30,
            },
        ],
        Hdr = Defaults.Hdr,
    };

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public PartyMultiSetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Party multi sets should replace the sent co-op party, keep the other starter parties and select the sent party id")]
    public async Task Test1()
    {
        When("I set co-op party two");
        var response = await SetMultiPartiesAsync();

        Then("I expect five co-op parties with party two replaced, and party two selected");
        var expected = ExpectedViewModels.StarterMultiParties().ToList();
        expected[1] = new MultiPartyStructViewModel(
            2,
            [
                new MultiPartySlotStructViewModel("c00000001", 10),
                new MultiPartySlotStructViewModel("c00000002", 20),
                new MultiPartySlotStructViewModel(string.Empty, 0),
            ],
            [41],
            7,
            8,
            30);
        await response.ShouldBeOkWithGameResponseAsync(new PartyMultiSetsResponseViewModel(
            0,
            ExpectedViewModels.StarterUserStatus(multiPartyId: 2),
            expected));
    }

    [Fact(DisplayName = "Party multi sets should save the merged co-op parties and the selected co-op party id")]
    public async Task Test2()
    {
        When("I set co-op party two");
        await SetMultiPartiesAsync();

        Then("I expect the player to have been saved with five co-op parties and party two selected");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.SelectedMultiPartyId == 2
                && player.MultiParties!.Count == 5
                && player.MultiParties[1].Slots[1].CharacterId == "c00000002"
                && player.MultiParties[1].MasterItemIds.SequenceEqual(new long[] { 41 }))),
            Times.Once());
    }

    [Fact(DisplayName = "Party multi sets should ignore co-op parties the game does not have and keep the selection when the sent party id is missing")]
    public async Task Test3()
    {
        Given("the client sends a sixth co-op party, an empty entry, and no party id");
        _request.PartyId = null;
        _request.MultiParties = [new TestMultiPartyRequestViewModel { PartyId = 6, Slots = [new TestMultiPartySlotRequestViewModel { CharacterId = "c00000002" }] }, null];

        When("I set the co-op parties");
        var response = await SetMultiPartiesAsync();

        Then("I expect the starter co-op parties with party one selected");
        await response.ShouldBeOkWithGameResponseAsync(new PartyMultiSetsResponseViewModel(
            0,
            ExpectedViewModels.StarterUserStatus(),
            ExpectedViewModels.StarterMultiParties()));
    }

    [Fact(DisplayName = "Party multi sets should store empty values for the slot and party fields the client leaves out")]
    public async Task Test4()
    {
        Given("the client sends co-op party three with an empty slot entry, a slot of no fields and no items, titles or score");
        _request.MultiParties = [new TestMultiPartyRequestViewModel { PartyId = 3, Slots = [null, new TestMultiPartySlotRequestViewModel()] }];

        When("I set the co-op parties");
        var response = await SetMultiPartiesAsync();

        Then("I expect co-op party three with two empty slots and zero values");
        var body = await response.ReadGameContentAsAsync<PartyMultiSetsResponseViewModel>();
        body.MultiParties[2].Should().BeEquivalentTo(new MultiPartyStructViewModel(
            3,
            [new MultiPartySlotStructViewModel(string.Empty, 0), new MultiPartySlotStructViewModel(string.Empty, 0)],
            [],
            0,
            0,
            0));
    }

    [Fact(DisplayName = "Party multi sets should only change the selection when the client sends no co-op parties")]
    public async Task Test5()
    {
        Given("the client sends no co-op parties and selects party four");
        _request.MultiParties = null;
        _request.PartyId = 4;

        When("I set the co-op parties");
        var response = await SetMultiPartiesAsync();

        Then("I expect the starter co-op parties with party four selected");
        var body = await response.ReadGameContentAsAsync<PartyMultiSetsResponseViewModel>();
        body.UserStatus.MultiPartyId.Should().Be(4);
        body.MultiParties.Should().BeEquivalentTo(ExpectedViewModels.StarterMultiParties());
    }

    [Fact(DisplayName = "Party multi sets should store a co-op party with no slots when the client leaves the slots out")]
    public async Task Test6()
    {
        Given("the client sends co-op party two without slots");
        _request.MultiParties = [new TestMultiPartyRequestViewModel { PartyId = 2 }];

        When("I set the co-op parties");
        var response = await SetMultiPartiesAsync();

        Then("I expect co-op party two with no slots");
        var body = await response.ReadGameContentAsAsync<PartyMultiSetsResponseViewModel>();
        body.MultiParties[1].Slots.Should().BeEmpty();
    }

    [Fact(DisplayName = "Party multi sets should return bad request when no player has the user id")]
    public async Task Test7()
    {
        Given("no player has the user id");
        _player = default;

        When("I set the co-op parties");
        var response = await SetMultiPartiesAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    #region Helpers

    private Task<HttpResponseMessage> SetMultiPartiesAsync() =>
        _httpClient.PostGameAsync("/api/party/multi/sets", _request, Defaults.PlayerId);

    #endregion
}
