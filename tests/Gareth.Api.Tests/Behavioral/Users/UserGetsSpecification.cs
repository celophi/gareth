using System.Text.Json;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public UserGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

        _responseSigningProviderMock = webApplicationFactory.Mock<IResponseSigningProvider>();
        _responseSigningProviderMock
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "User gets should return every collection empty, not null, for a new account")]
    public async Task Test1()
    {
        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the response to be ok");
        response.ShouldBeOk();

        Then("I expect a success code and the following empty collections");
        var body = await response.ReadGameContentAsAsync<Dictionary<string, JsonElement>>();
        body["code"].GetInt32().Should().Be(0);
        body.Where(field => field.Key != "code").Should().OnlyContain(field =>
            field.Value.ValueKind == JsonValueKind.Array && field.Value.GetArrayLength() == 0);
        body.Keys.Should().BeEquivalentTo(
            "code", "items", "characters", "memoryGems", "equipments", "multiParties", "parties", "points",
            "supportParties", "costumes", "weapons", "weaponLevels", "linkLevels", "questChapters", "questStatuses",
            "questEpisodeTickets", "stamps", "titles", "tutorials", "exchanges", "lotteries", "bingoMissionSheets",
            "rankingParties", "abysses", "abyssTickets", "abyssCharacters", "tokens");
    }

    [Fact(DisplayName = "User gets should return the player's completed tutorials")]
    public async Task Test3()
    {
        Given("the player has completed two tutorials");
        _player = _player! with { CompletedTutorialIds = [14001000001, 14001000002] };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the tutorials as master tutorial ids");
        var body = await response.ReadGameContentAsAsync<Dictionary<string, JsonElement>>();
        body["tutorials"].GetRawText().Should().Be("[{\"masterTutorialId\":14001000001},{\"masterTutorialId\":14001000002}]");
    }

    [Fact(DisplayName = "User gets should return bad request when no player has the user id")]
    public async Task Test2()
    {
        Given("no player has the user id");
        _player = default;

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    #region Helpers

    private Task<HttpResponseMessage> GetUserAsync() => _httpClient.PostGameAsync("/api/user/gets", _request, Defaults.PlayerId);

    #endregion
}
