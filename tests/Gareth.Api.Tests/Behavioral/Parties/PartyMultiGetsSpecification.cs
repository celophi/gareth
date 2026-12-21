using Gareth.Api.Parties;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Parties;

public class PartyMultiGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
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

    public PartyMultiGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Party multi gets should return five co-op parties led by the avatar when the player has stored none")]
    public async Task Test1()
    {
        When("I get the co-op parties");
        var response = await GetMultiPartiesAsync();

        Then("I expect the five starter co-op parties");
        await response.ShouldBeOkWithGameResponseAsync(new PartyMultiGetsResponseViewModel(0, ExpectedViewModels.StarterMultiParties()));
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
        var body = await response.ReadGameContentAsAsync<PartyMultiGetsResponseViewModel>();
        body.MultiParties.Should().ContainSingle().Which.Slots.Single().CharacterId.Should().Be("c00000002");
    }

    #region Helpers

    private Task<HttpResponseMessage> GetMultiPartiesAsync() =>
        _httpClient.PostGameAsync("/api/party/multi/gets", _request, Defaults.PlayerId);

    #endregion
}
