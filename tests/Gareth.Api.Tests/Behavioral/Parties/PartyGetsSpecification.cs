using Gareth.Api.Parties;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Parties;

public class PartyGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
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

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public PartyGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Party gets should return starter parties one to seven when the player has stored none")]
    public async Task Test1()
    {
        When("I get the parties");
        var response = await GetPartiesAsync();

        Then("I expect the avatar in every party and the companion in party one");
        await response.ShouldBeOkWithGameResponseAsync(
            new PartyGetsResponseViewModel(0, ExpectedViewModels.StarterParties()));
    }

    [Fact(DisplayName = "Party gets should return the starter parties when the player's stored party list is empty")]
    public async Task Test2()
    {
        Given("the player has an empty party list");
        _player = _player! with { Parties = [] };

        When("I get the parties");
        var response = await GetPartiesAsync();

        Then("I expect the starter parties");
        await response.ShouldBeOkWithGameResponseAsync(
            new PartyGetsResponseViewModel(0, ExpectedViewModels.StarterParties()));
    }

    [Fact(DisplayName = "Party gets should return the player's stored parties with their items, titles and scores")]
    public async Task Test3()
    {
        Given("the player has stored one party");
        _player = _player! with
        {
            Parties =
            [
                new PartyDataModel
                {
                    PartyId = 3,
                    Slots = [new PartySlotDataModel { MainCharacterId = "c00000002", SubCharacterId = "c00000001", MainScore = 10, SubScore = 5 }],
                    MasterItemIds = [41, 42],
                    MasterUserTitleId = 7,
                    MasterUserTitleIdForEfficacy = 8,
                    Score = 15,
                },
            ],
        };

        When("I get the parties");
        var response = await GetPartiesAsync();

        Then("I expect the stored party only");
        await response.ShouldBeOkWithGameResponseAsync(new PartyGetsResponseViewModel(
            0,
            [new PartyStructViewModel(3, [new PartySlotStructViewModel("c00000002", "c00000001", 10, 5)], [41, 42], 7, 8, 15)]));
    }

    [Fact(DisplayName = "Party gets should return bad request when no player has the user id")]
    public async Task Test4()
    {
        Given("no player has the user id");
        _player = default;

        When("I get the parties");
        var response = await GetPartiesAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    #region Helpers

    private Task<HttpResponseMessage> GetPartiesAsync() =>
        _httpClient.PostGameAsync("/api/party/gets", _request, Defaults.PlayerId);

    #endregion
}
