using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Titles;

public class TitleStartSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private string? _playerId = Defaults.PlayerId;
    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestTitleStartRequestViewModel _request = new()
    {
        DummyParameter = 0,
        Language = 2,
        Hdr = Defaults.Hdr,
    };

    public TitleStartSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Title start should return the player's user status with full stamina")]
    public async Task Test1()
    {
        Given("the player has named themselves");
        _player = _player! with { Name = "Quilta", Gender = 2 };

        When("I start the title");
        var response = await StartTitleAsync();

        Then("I expect the response to be ok with the following user status");
        await response.ShouldBeOkWithGameResponseAsync(new TestTitleStartResponseViewModel
        {
            Code = 0,
            UserStatus = new TestUserStatusViewModel
            {
                Name = "Quilta",
                Comment = string.Empty,
                Gender = 2,
                UserRank = new TestUserRankViewModel { Exp = 0, Level = 1 },
                Stamina = new TestStaminaViewModel { Quantity = 50, MaxQuantity = 50, LastUpdatedTime = 1797154200 },
                EventStamina = new TestStaminaViewModel { Quantity = 50, MaxQuantity = 50, LastUpdatedTime = 1797154200 },
                PartyId = 1,
                MultiPartyId = 1,
                FavoriteMasterCharacterId = 0,
                RegisteredAt = 1796112000,
            },
            IgnoreMasters = [],
            Announcements = [],
        });
    }

    [Fact(DisplayName = "Title start should look up the player by the account number in the user id")]
    public async Task Test2()
    {
        When("I start the title");
        await StartTitleAsync();

        Then("I expect the player to have been looked up by its account number");
        _gameDatabaseProviderMock.Verify(a => a.GetPlayerByNumberAsync(1), Times.Once());
    }

    [Theory(DisplayName = "Title start should return bad request when the player id ")]
    [InlineData("is missing", null)]
    [InlineData("is not a number", "abc")]
    [InlineData("is an x_uid instead", "1000000000000001")]
    public async Task Test3(string _, string? playerId)
    {
        Given("the player id is invalid");
        _playerId = playerId;

        When("I start the title");
        var response = await StartTitleAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerIdInvalid",
            "The supplied player id is invalid. It must be a decimal user id.");
    }

    [Fact(DisplayName = "Title start should return bad request when no player has the user id")]
    public async Task Test4()
    {
        Given("no player has the user id");
        _player = default;

        When("I start the title");
        var response = await StartTitleAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    #region Helpers

    private Task<HttpResponseMessage> StartTitleAsync() => _httpClient.PostGameAsync("/api/title/start", _request, _playerId);

    #endregion
}
