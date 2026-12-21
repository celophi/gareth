using Gareth.Api.Protocol;
using Gareth.Api.Lotteries;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Players;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Lotteries;

public class LotteryGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long LotteryId = 6001000101;
    private const long EarlierTodayUnixSeconds = Defaults.UtcNowUnixSeconds - 3600;
    private const long YesterdayUnixSeconds = Defaults.UtcNowUnixSeconds - 86400;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestLotteryGetsRequestViewModel _request = new()
    {
        MasterLotteryShopIds = [1, 2],
        Hdr = Defaults.Hdr,
    };

    public LotteryGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Lottery gets should return an undrawn tutorial lottery for a player who has drawn nothing")]
    public async Task Test1()
    {
        When("I get the lotteries");
        var response = await GetLotteriesAsync();

        Then("I expect only the tutorial lottery, never drawn");
        await response.ShouldBeOkWithGameResponseAsync(new LotteryGetsResponseViewModel(
            0,
            [new LotteryStructViewModel(Player.TutorialLotteryId, 0, 0, Defaults.RegisteredAtGameTime, 0, 0, 0, Defaults.RegisteredAtGameTime)],
            []));
    }

    [Fact(DisplayName = "Lottery gets should count the tutorial lottery as drawn once the player has passed the tutorial's lottery step")]
    public async Task Test2()
    {
        Given("the player completed the tutorial's lottery step before lotteries were stored");
        _player = _player! with { CompletedTutorialIds = [Player.TutorialLotteryStepId] };

        When("I get the lotteries");
        var response = await GetLotteriesAsync();

        Then("I expect the tutorial lottery drawn once");
        var body = await response.ReadGameContentAsAsync<LotteryGetsResponseViewModel>();
        body.Lotteries.Single().DrawCount.Should().Be(1);
    }

    [Theory(DisplayName = "Lottery gets should return a stored lottery's daily draw count when its last draw was ")]
    [InlineData("today", EarlierTodayUnixSeconds, 2)]
    [InlineData("yesterday", YesterdayUnixSeconds, 0)]
    public async Task Test3(string _, long lastDrawAt, int expectedDailyCount)
    {
        Given("the player drew a lottery five times, twice on the day of the last draw");
        _player = _player! with
        {
            Lotteries =
            [
                new LotteryDataModel { MasterLotteryId = Player.TutorialLotteryId, DrawCount = 1, DailyDrawCount = 1, LastDrawAt = Defaults.RegisteredAtUnixSeconds, RegisteredAt = Defaults.RegisteredAtUnixSeconds },
                new LotteryDataModel { MasterLotteryId = LotteryId, DrawCount = 5, DailyDrawCount = 2, LastDrawAt = lastDrawAt, RegisteredAt = Defaults.RegisteredAtUnixSeconds },
            ],
        };

        When("I get the lotteries");
        var response = await GetLotteriesAsync();

        Then("I expect the stored lottery with a daily count only for today");
        var body = await response.ReadGameContentAsAsync<LotteryGetsResponseViewModel>();
        body.Lotteries.Should().ContainEquivalentOf(new LotteryStructViewModel(
            LotteryId, 5, expectedDailyCount, GameTime.Of(DateTimeOffset.FromUnixTimeSeconds(lastDrawAt)), 5, 0, 0, Defaults.RegisteredAtGameTime));
        body.Lotteries.Should().HaveCount(2);
    }

    [Fact(DisplayName = "Lottery gets should return bad request when no player has the user id")]
    public async Task Test4()
    {
        Given("no player has the user id");
        _player = default;

        When("I get the lotteries");
        var response = await GetLotteriesAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    #region Helpers

    private Task<HttpResponseMessage> GetLotteriesAsync() =>
        _httpClient.PostGameAsync("/api/lottery/gets", _request, Defaults.PlayerId);

    #endregion
}
