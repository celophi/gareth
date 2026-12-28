using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Characters;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserClientIdSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private AccountDataModel? _account = TestDevice.Account;

    private readonly PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestClientIdRequestViewModel _request = new()
    {
        XUid = Defaults.XUid,
        Hdr = Defaults.Hdr,
    };

    public UserClientIdSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _account);

        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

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

    [Fact(DisplayName = "User client id should return the user id of the account with the x_uid")]
    public async Task Test1()
    {
        When("I get the client id");
        var response = await GetClientIdAsync("/api/user/client/id", _request);

        Then("I expect the response to be ok with the following user id");
        await response.ShouldBeOkWithGameResponseAsync(new TestClientIdResponseViewModel
        {
            Code = 0,
            UserId = 1000001,
        });
    }

    [Fact(DisplayName = "User client id should look up the account by the account number in the x_uid")]
    public async Task Test2()
    {
        When("I get the client id");
        await GetClientIdAsync("/api/user/client/id", _request);

        Then("I expect the account to have been looked up by its number");
        _gameDatabaseProviderMock.Verify(a => a.GetAccountByNumberAsync(1), Times.AtLeastOnce());
    }

    [Theory(DisplayName = "User client id should return bad request when the x_uid ")]
    [InlineData("is missing", null)]
    [InlineData("is not a number", "abc")]
    [InlineData("is a user id instead", "1000001")]
    public async Task Test3(string _, string? xuid)
    {
        Given("the x_uid is invalid");
        _request.XUid = xuid;

        When("I get the client id");
        var response = await GetClientIdAsync("/api/user/client/id", _request);

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "XUidInvalid",
            "The supplied x_uid is invalid. It must be a decimal account id.");
    }

    [Fact(DisplayName = "User client id should return bad request when no account has the x_uid")]
    public async Task Test4()
    {
        Given("no account has the x_uid");
        _account = default;

        When("I get the client id");
        var response = await GetClientIdAsync("/api/user/client/id", _request);

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AccountNotFound",
            "No account matches the supplied identity.");
    }

    [Fact(DisplayName = "User client id should return bad request and enroll no player when the x_uid belongs to another account than the one that signed")]
    public async Task Test5()
    {
        Given("the request names the x_uid of account 2, but account 1 signs it");
        _request.XUid = "1000000000000002";

        When("I get the client id");
        var response = await GetClientIdAsync("/api/user/client/id", _request);

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "XUidNotOwned",
            "The supplied x_uid belongs to another account than the one that signed the request.");

        Then("I expect no player to have been stored");
        _gameDatabaseProviderMock.Verify(a => a.InsertPlayerIfAbsentAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "User client id should answer when the device's clock is wrong, since the client sets its clock from this response")]
    public async Task Test6()
    {
        Given("the device's clock is a year behind");
        var request = GameHttpRequest.Signed("/api/user/client/id", _request, Defaults.XUid, "1765618200");

        When("I get the client id");
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect the response to be ok");
        response.ShouldBeOk();
    }

    [Fact(DisplayName = "User client id should return bad request when another device signed the request")]
    public async Task Test7()
    {
        Given("a request that another device signed");
        var request = GameHttpRequest.Signed("/api/user/client/id", _request, Defaults.XUid);
        request.ReplaceHeader("x-signature", TestDevice.SignAsAnotherDevice([1, 2, 3]));

        When("I get the client id");
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "SignatureInvalid",
            "The request is not signed with the device key of the account it names.");
    }

    [Fact(DisplayName = "User client id should enroll a new player for the account")]
    public async Task Test8()
    {
        When("I get the client id");
        await GetClientIdAsync("/api/user/client/id", _request);

        Then("I expect the following unnamed player to have been stored if absent");
        _gameDatabaseProviderMock.Verify(
            a => a.InsertPlayerIfAbsentAsync(ItShould.Be(new PlayerDataModel
            {
                CompanionMasterCharacterId = StarterRoster.HoneycombMasterCharacterId,
                Number = 1,
                Name = string.Empty,
                Comment = string.Empty,
                Gender = 0,
                FavoriteMasterCharacterId = 0,
                CompletedTutorialIds = new List<long>(),
                Lotteries = new List<LotteryDataModel>
                {
                    new LotteryDataModel
                    {
                        MasterLotteryId = 6002000101,
                        DrawCount = 0,
                        LastDrawAt = Defaults.UtcNowUnixSeconds,
                        RegisteredAt = Defaults.UtcNowUnixSeconds,
                    },
                },
                Region = "us",
                RankLevel = 1,
                RegisteredAt = Defaults.UtcNowUnixSeconds,
            })),
            Times.Once());
    }

    [Fact(DisplayName = "User client id should not enroll a player when no account has the x_uid")]
    public async Task Test9()
    {
        Given("no account has the x_uid");
        _account = default;

        When("I get the client id");
        await GetClientIdAsync("/api/user/client/id", _request);

        Then("I expect no player to have been stored");
        _gameDatabaseProviderMock.Verify(a => a.InsertPlayerIfAbsentAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "User client id should sign exactly the bytes of the response body")]
    public async Task Test10()
    {
        When("I get the client id");
        var response = await GetClientIdAsync("/api/user/client/id", _request);

        Then("I expect the signature header to carry the signature");
        response.Headers.GetValues("x-signature").Should().Equal(Defaults.Signature);

        Then("I expect the response body to have been signed");
        var body = await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
        _responseSigningProviderMock.Verify(a => a.Sign(ItShould.Be(body)), Times.Once());
    }

    [Fact(DisplayName = "User client id should send the game body content type and the server headers")]
    public async Task Test11()
    {
        When("I get the client id");
        var response = await GetClientIdAsync("/api/user/client/id", _request);

        Then("I expect the game body content type");
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/game-body");

        Then("I expect the server timestamp in epoch seconds");
        response.Headers.GetValues("x-server-timestamp").Should().Equal("1797154200");

        Then("I expect the server hash");
        response.Headers.GetValues("x-server-hash").Should().Equal("gareth");

        Then("I expect no asset hash because no catalog hash is configured");
        response.Headers.Contains("x-asset-hash").Should().BeFalse();
    }

    [Fact(DisplayName = "User client id should answer when the patched client pads the path with slashes")]
    public async Task Test12()
    {
        When("I get the client id through a slash padded path");
        var response = await GetClientIdAsync(_httpClient.SlashPadded("/api/user/client/id"), _request);

        Then("I expect the response to be ok");
        response.ShouldBeOk();
    }

    [Fact(DisplayName = "User client id should return bad request when the body is not game encoded")]
    public async Task Test13()
    {
        When("I get the client id with a plain json body");
        var response = await _httpClient.SendAsync(
            GameHttpRequest.Signed("/api/user/client/id", """{"x_uid":"1000000000000001"}"""u8.ToArray(), Defaults.XUid),
            TestContext.Current.CancellationToken);

        Then("I expect a bad request whose problem says the body could not be read");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "https://tools.ietf.org/html/rfc9110#section-15.5.1", "The request body could not be read.");
    }

    #region Helpers

    private Task<HttpResponseMessage> GetClientIdAsync(string path, TestClientIdRequestViewModel request) =>
        _httpClient.PostGameAsync(path, request, Defaults.XUid);

    #endregion
}
