using Gareth.Api.Parties;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Parties;

public class PartySetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestPartySetsRequestViewModel _request = new()
    {
        PartyId = 2,
        Parties =
        [
            new TestPartyRequestViewModel
            {
                PartyId = 2,
                Slots =
                [
                    new TestPartySlotRequestViewModel { MainCharacterId = "c00000002", SubCharacterId = string.Empty, MainScore = 10, SubScore = 0 },
                    new TestPartySlotRequestViewModel { MainCharacterId = "c00000001", SubCharacterId = string.Empty, MainScore = 20, SubScore = 0 },
                    new TestPartySlotRequestViewModel { MainCharacterId = string.Empty, SubCharacterId = string.Empty, MainScore = 0, SubScore = 0 },
                ],
                MasterItemIds = [41],
                MasterUserTitleId = 7,
                MasterUserTitleIdForEfficacy = 8,
                Score = 30,
            },
        ],
        Hdr = Defaults.Hdr,
    };

    public PartySetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Party sets should replace the sent party, keep the other starter parties and select the sent party id")]
    public async Task Test1()
    {
        When("I set party two");
        var response = await SetPartiesAsync();

        Then("I expect all seven parties with party two replaced, and party two selected");
        var expectedParties = ExpectedViewModels.StarterParties().ToList();
        expectedParties[1] = new PartyStructViewModel(
            2,
            [
                new PartySlotStructViewModel("c00000002", string.Empty, 10, 0),
                new PartySlotStructViewModel("c00000001", string.Empty, 20, 0),
                new PartySlotStructViewModel(string.Empty, string.Empty, 0, 0),
            ],
            [41],
            7,
            8,
            30);
        await response.ShouldBeOkWithGameResponseAsync(new PartySetsResponseViewModel(
            0,
            ExpectedViewModels.StarterUserStatus(partyId: 2),
            expectedParties));
    }

    [Fact(DisplayName = "Party sets should save the merged parties and the selected party id")]
    public async Task Test2()
    {
        When("I set party two");
        await SetPartiesAsync();

        Then("I expect the player to have been saved with seven parties and party two selected");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.SelectedPartyId == 2
                && player.Parties!.Count == 7
                && player.Parties[1].Slots[0].MainCharacterId == "c00000002"
                && player.Parties[1].MasterItemIds.SequenceEqual(new long[] { 41 }))),
            Times.Once());
    }

    [Fact(DisplayName = "Party sets should keep the parties the player stored earlier")]
    public async Task Test3()
    {
        Given("the player stored party one with only the companion");
        _player = _player! with
        {
            Parties = [new PartyDataModel { PartyId = 1, Slots = [new PartySlotDataModel { MainCharacterId = "c00000002" }] }],
        };

        When("I set party two");
        var response = await SetPartiesAsync();

        Then("I expect the stored party one and the new party two only");
        var body = await response.ReadGameContentAsAsync<PartySetsResponseViewModel>();
        body.UpdatedParties.Select(party => party.PartyId).Should().Equal(1, 2);
        body.UpdatedParties[0].Slots.Single().MainCharacterId.Should().Be("c00000002");
    }

    [Theory(DisplayName = "Party sets should keep the selected party when the sent party id ")]
    [InlineData("is missing", null)]
    [InlineData("is zero", 0)]
    [InlineData("names no party", 9)]
    public async Task Test4(string _, int? partyId)
    {
        Given("the request's party id cannot be selected");
        _request.PartyId = partyId;

        When("I set party two");
        var response = await SetPartiesAsync();

        Then("I expect party one to stay selected");
        var body = await response.ReadGameContentAsAsync<PartySetsResponseViewModel>();
        body.UpdatedUserStatus.PartyId.Should().Be(1);
    }

    [Fact(DisplayName = "Party sets should store empty values for the slot and party fields the client leaves out")]
    public async Task Test5()
    {
        Given("the client sends party two with a slot of no fields and no items, titles or score");
        _request.Parties = [new TestPartyRequestViewModel { PartyId = 2, Slots = [new TestPartySlotRequestViewModel()] }];

        When("I set party two");
        var response = await SetPartiesAsync();

        Then("I expect party two with an empty slot and zero values");
        var body = await response.ReadGameContentAsAsync<PartySetsResponseViewModel>();
        body.UpdatedParties[1].Should().BeEquivalentTo(
            new PartyStructViewModel(2, [new PartySlotStructViewModel(string.Empty, string.Empty, 0, 0)], [], 0, 0, 0));
    }

    [Fact(DisplayName = "Party sets should store a party with no slots when the client leaves the slots out")]
    public async Task Test6()
    {
        Given("the client sends party two without slots");
        _request.Parties = [new TestPartyRequestViewModel { PartyId = 2 }];

        When("I set party two");
        var response = await SetPartiesAsync();

        Then("I expect party two with no slots");
        var body = await response.ReadGameContentAsAsync<PartySetsResponseViewModel>();
        body.UpdatedParties[1].Slots.Should().BeEmpty();
    }

    [Fact(DisplayName = "Party sets should only change the selection when the client sends no parties")]
    public async Task Test7()
    {
        Given("the client sends no parties and selects party three");
        _request.Parties = null;
        _request.PartyId = 3;

        When("I set the parties");
        var response = await SetPartiesAsync();

        Then("I expect the starter parties with party three selected");
        await response.ShouldBeOkWithGameResponseAsync(new PartySetsResponseViewModel(
            0,
            ExpectedViewModels.StarterUserStatus(partyId: 3),
            ExpectedViewModels.StarterParties()));
    }

    [Fact(DisplayName = "Party sets should return bad request when no player has the user id")]
    public async Task Test8()
    {
        Given("no player has the user id");
        _player = default;

        When("I set the parties");
        var response = await SetPartiesAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    #region Helpers

    private Task<HttpResponseMessage> SetPartiesAsync() =>
        _httpClient.PostGameAsync("/api/party/sets", _request, Defaults.PlayerId);

    #endregion
}
