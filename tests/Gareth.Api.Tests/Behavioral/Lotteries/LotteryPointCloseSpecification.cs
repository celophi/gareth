using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Lotteries;

public class LotteryPointCloseSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long TradePointItemId = 1090001;
    private const long ExchangeGroupId = 420034000023;
    private const long ExchangePointId = 401020013;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Items = [new() { MasterId = TradePointItemId, Quantity = 40 }],
    };

    private readonly TestDummyParameterRequestViewModel _request = new()
    {
        DummyParameter = 0,
        Hdr = Defaults.Hdr,
    };

    public LotteryPointCloseSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback((PlayerDataModel saved) => _player = saved)
            .ReturnsAsync(PlayerSave.Saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.LotteryPointItems)
            .Returns([new LotteryPointItemMasterInfo(TradePointItemId, 6001000101, 10000, 1, ExchangeGroupId, ReleaseWindow.Always)]);
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(ExchangeGroupId))
            .Returns([new QuestRewardMasterInfo(415034002301, ExchangeGroupId, QuestRewardMasterInfo.PointRewardType, ExchangePointId, 1)]);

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

    [Fact(DisplayName = "Lottery point close should turn a closed banner's trade points into exchange points")]
    public async Task Test1()
    {
        When("I close the trade points");
        var response = await CloseAsync();

        Then("I expect the trade point item at zero and 40 exchange points in the reward");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        var reward = body.GetProperty("reward");
        reward.GetProperty("items").GetRawText().Should().Be($$"""[{"masterItemId":{{TradePointItemId}},"quantity":0}]""");
        reward.GetProperty("points").GetRawText().Should().Be($$"""[{"masterPointId":{{ExchangePointId}},"quantity":40}]""");
        body.ShouldContainNoNulls();
    }

    [Fact(DisplayName = "Lottery point close should save the trade points spent and the exchange points kept")]
    public async Task Test2()
    {
        When("I close the trade points");
        await CloseAsync();

        Then("I expect the player saved with no trade points and 40 exchange points");
        _player!.Items.Should().NotContain(item => item.MasterId == TradePointItemId && item.Quantity > 0);
        _player.Points.Should().ContainSingle(point => point.MasterId == ExchangePointId && point.Quantity == 40);
    }

    [Fact(DisplayName = "Lottery point close should return an empty reward and save nothing when no trade points are held")]
    public async Task Test3()
    {
        Given("a player with no trade points");
        _player = _player! with { Items = [] };

        When("I close the trade points");
        var response = await CloseAsync();

        Then("I expect an empty reward and nothing saved");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("reward").GetProperty("points").GetArrayLength().Should().Be(0);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    #region Helpers

    private Task<HttpResponseMessage> CloseAsync() =>
        _httpClient.PostGameAsync("/api/lottery/point/close", _request, Defaults.PlayerId);

    #endregion
}
