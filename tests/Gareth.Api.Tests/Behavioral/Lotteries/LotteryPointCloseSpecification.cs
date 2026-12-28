using Gareth.Api.Tests.TestModels.Lotteries;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Lotteries;

public class LotteryPointCloseSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long TradePointItemId = 1090001;
    private const long ExchangeGroupId = 420034000023;
    private const long ExchangePointId = 401020013;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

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
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.LotteryPointItems)
            .Returns([new LotteryPointItemMasterInfo(TradePointItemId, 6001000101, 10000, 1, ExchangeGroupId, ReleaseWindow.Always)]);
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(ExchangeGroupId))
            .Returns([new QuestRewardMasterInfo(415034002301, ExchangeGroupId, RewardType.Point, ExchangePointId, 1)]);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Lottery point close should turn a closed banner's trade points into exchange points")]
    public async Task Test1()
    {
        When("I close the trade points");
        var response = await CloseAsync();

        Then("I expect the trade point item at zero and 40 exchange points in the reward");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestLotteryPointCloseResponseViewModel>();
        var reward = body.Reward;
        reward.Items.Should().Equal(new TestItemViewModel { MasterItemId = TradePointItemId, Quantity = 0 });
        reward.Points.Should().Equal(new TestPointViewModel { MasterPointId = ExchangePointId, Quantity = 40 });
        await response.ShouldContainNoNullsAsync();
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
        var body = await response.ReadGameContentAsAsync<TestLotteryPointCloseResponseViewModel>();
        body.Reward.Points.Should().BeEmpty();
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    #region Helpers

    private Task<HttpResponseMessage> CloseAsync() =>
        _httpClient.PostGameAsync("/api/lottery/point/close", _request, Defaults.PlayerId);

    #endregion
}
