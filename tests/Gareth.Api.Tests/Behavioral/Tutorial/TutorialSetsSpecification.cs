using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Tutorial;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Tutorial;

public class TutorialSetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long GiftTutorialId = 14001000302;
    private const long LotteryEquipmentGroupId = 520000006000;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IRandomProvider> _randomProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private List<QuestRewardMasterInfo> _giftRewards = [];

    private readonly TestTutorialSetsRequestViewModel _request = new()
    {
        Tutorials = [new(14001000001), new(14001000002)],
    };

    public TutorialSetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);

        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.TutorialRewardsOf(It.IsAny<long>()))
            .Returns((long tutorialId) => tutorialId == GiftTutorialId ? _giftRewards : []);
        _masterDataProviderMock
            .Setup(a => a.LotteryEquipmentsOf(LotteryEquipmentGroupId))
            .Returns(
            [
                new(1, 1, LotteryEquipmentMasterInfo.RolledEquipmentType, 1, 2, EquipmentTypes.Head, 0, 10000),
                new(2, 2, LotteryEquipmentMasterInfo.RolledEquipmentType, 1, 2, EquipmentTypes.Body, 0, 10000),
            ]);
        _masterDataProviderMock.Setup(a => a.EquipmentsOf(1)).Returns([new(3001001101, 1), new(3001001201, 2)]);
        _masterDataProviderMock
            .Setup(a => a.EquipmentMainOptionsOf(It.IsAny<int>()))
            .Returns([new(3004010101, 1, 1, false)]);
        _masterDataProviderMock.Setup(a => a.EquipmentSubOptionsOf(It.IsAny<int>())).Returns([]);
        _masterDataProviderMock.Setup(a => a.EquipmentSubOptionRatesOf(It.IsAny<int>())).Returns([]);

        _randomProviderMock = webApplicationFactory.Mock<IRandomProvider>();
        _randomProviderMock.Setup(a => a.NextInt(It.IsAny<int>())).Returns(0);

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

    [Fact(DisplayName = "Tutorial sets should echo the completed tutorials with an empty reward")]
    public async Task Test1()
    {
        When("I complete two tutorials");
        var response = await SetTutorialsAsync();

        Then("I expect the same tutorials back and no reward");
        await response.ShouldBeOkWithGameResponseAsync(new TutorialSetsResponseViewModel(
            0,
            [new TutorialStructViewModel(14001000001), new TutorialStructViewModel(14001000002)],
            RewardStructViewModel.Empty));
    }

    [Fact(DisplayName = "Tutorial sets should add the new tutorials to the ones the player completed before, once each")]
    public async Task Test2()
    {
        Given("the player completed the first tutorial before");
        _player = _player! with { CompletedTutorialIds = [14001000001] };

        When("I complete the first and second tutorials");
        await SetTutorialsAsync();

        Then("I expect the player to have been saved with each tutorial once, in completion order");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.CompletedTutorialIds.SequenceEqual(new long[] { 14001000001, 14001000002 }))),
            Times.Once());
    }

    [Fact(DisplayName = "Tutorial sets should complete nothing and echo nothing when the client sends no tutorials")]
    public async Task Test3()
    {
        Given("the client sends no tutorials field");
        _request.Tutorials = null;

        When("I complete the tutorials");
        var response = await SetTutorialsAsync();

        Then("I expect an empty tutorial list");
        var body = await response.ReadGameContentAsAsync<TutorialSetsResponseViewModel>();
        body.UpdatedTutorials.Should().BeEmpty();

        Then("I expect the player to have been saved with no tutorials");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.CompletedTutorialIds.Count == 0)),
            Times.Once());
    }

    [Fact(DisplayName = "Tutorial sets should return bad request when no player has the user id")]
    public async Task Test4()
    {
        Given("no player has the user id");
        _player = default;

        When("I complete two tutorials");
        var response = await SetTutorialsAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    [Fact(DisplayName = "Tutorial sets should grant every piece of every set when the tutorial's gift is two sets of equipment")]
    public async Task Test5()
    {
        Given("a tutorial whose gift is two sets of a helmet and an armor");
        _giftRewards = [new(416100000202, 420061000002, QuestRewardMasterInfo.LotteryEquipmentRewardType, LotteryEquipmentGroupId, 2)];
        _request.Tutorials = [new(GiftTutorialId)];

        When("I complete the tutorial");
        var response = await SetTutorialsAsync();

        Then("I expect four pieces");
        var body = await response.ReadGameContentAsAsync<TutorialSetsResponseViewModel>();
        body.Reward.Equipments.Select(equipment => (equipment.EquipmentId, equipment.MasterEquipmentId)).Should().Equal(
            ("e00000001", 3001001101), ("e00000002", 3001001201), ("e00000003", 3001001101), ("e00000004", 3001001201));

        Then("I expect the player to have been saved once, with the tutorial and its gift");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Equipments.Count == 4 && player.CompletedTutorialIds.Contains(GiftTutorialId))),
            Times.Once());
    }

    [Fact(DisplayName = "Tutorial sets should grant the items and the lucre when the tutorial's gift has them, and return the player's new totals")]
    public async Task Test6()
    {
        Given("a tutorial that gives upgrade material and lucre to a player who has 50 lucre");
        _player = _player! with { Points = [new() { MasterId = 401010001, Quantity = 50 }] };
        _giftRewards = [new(416100000101, 420061000001, 2, 1050001, 36), new(416100000102, 420061000001, 9, 401010001, 1000)];
        _request.Tutorials = [new(GiftTutorialId)];

        When("I complete the tutorial");
        var response = await SetTutorialsAsync();

        Then("I expect both");
        var reward = (await response.ReadGameJsonAsync()).GetProperty("reward");
        reward.GetProperty("items").GetRawText().Should().Be("""[{"masterItemId":1050001,"quantity":36}]""");
        reward.GetProperty("points").GetRawText().Should().Be("""[{"masterPointId":401010001,"quantity":1050}]""");

        Then("I expect both to have been saved");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Items.Single() == new BalanceDataModel { MasterId = 1050001, Quantity = 36 }
                && player.Points.Single() == new BalanceDataModel { MasterId = 401010001, Quantity = 1050 })),
            Times.Once());
    }

    [Fact(DisplayName = "Tutorial sets should grant a gift once when the client sends the tutorial again")]
    public async Task Test7()
    {
        Given("a player who completed the tutorial before");
        _giftRewards = [new(416100000202, 420061000002, QuestRewardMasterInfo.LotteryEquipmentRewardType, LotteryEquipmentGroupId, 2)];
        _player = _player! with { CompletedTutorialIds = [GiftTutorialId] };
        _request.Tutorials = [new(GiftTutorialId), new(GiftTutorialId)];

        When("I complete it again");
        var response = await SetTutorialsAsync();

        Then("I expect no gift");
        var body = await response.ReadGameContentAsAsync<TutorialSetsResponseViewModel>();
        body.Reward.Equipments.Should().BeEmpty();
    }

    #region Helpers

    private Task<HttpResponseMessage> SetTutorialsAsync() =>
        _httpClient.PostGameAsync("/api/tutorial/sets", _request, Defaults.PlayerId);

    #endregion
}
