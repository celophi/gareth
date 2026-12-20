using System.Text.Json;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.LoginBonuses;

public class LoginBonusReceiveSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long TicketId = 1080002;
    private const long FirstDayGroupId = 420051000006;
    private const long SecondDayGroupId = 420051000007;
    private const long EverydayFirstDayGroupId = 420050000001;
    private const long LucrePointId = 401010001;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestDummyParameterRequestViewModel _request = new()
    {
        DummyParameter = 0,
        Hdr = Defaults.Hdr,
    };

    public LoginBonusReceiveSpecification(WebApplicationFactoryFixture webApplicationFactory)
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
            .Setup(a => a.LoginBonuses)
            .Returns(
            [
                new LoginBonusMasterInfo(Player.BeginnerLoginBonusId, 2, 0, 1, ReleaseWindow.Always),
                new LoginBonusMasterInfo(Player.EverydayLoginBonusId, 0, 0, 0, ReleaseWindow.Always),
            ]);
        _masterDataProviderMock
            .Setup(a => a.LoginBonusContentsOf(Player.BeginnerLoginBonusId))
            .Returns(
            [
                new LoginBonusContentMasterInfo(Player.BeginnerLoginBonusId, 1, FirstDayGroupId),
                new LoginBonusContentMasterInfo(Player.BeginnerLoginBonusId, 2, SecondDayGroupId),
            ]);
        _masterDataProviderMock
            .Setup(a => a.LoginBonusContentsOf(Player.EverydayLoginBonusId))
            .Returns([new LoginBonusContentMasterInfo(Player.EverydayLoginBonusId, 1, EverydayFirstDayGroupId)]);
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId switch
            {
                FirstDayGroupId =>
                [
                    new(415100000601, groupId, QuestRewardMasterInfo.ItemRewardType, TicketId, 1),
                    new(415100000602, groupId, QuestRewardMasterInfo.GemRewardType, 0, 2700),
                ],
                SecondDayGroupId => [new(415100000701, groupId, QuestRewardMasterInfo.GemRewardType, 0, 100)],
                EverydayFirstDayGroupId => [new(415000000101, groupId, QuestRewardMasterInfo.PointRewardType, LucrePointId, 5000)],
                _ => [],
            });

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

    [Fact(DisplayName = "Login bonus receive should give a new player day 1 of the beginner bonus and of the everyday bonus, with the harvest ticket, the gems and the lucre")]
    public async Task Test1()
    {
        When("I receive the login bonus");
        var response = await ReceiveAsync();

        Then("I expect day 1 of both bonuses, received now, the special beginner bonus first");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("updatedLoginBonuses").GetRawText().Should().Be(
            $$"""[{"masterLoginBonusId":{{Player.BeginnerLoginBonusId}},"lastReceivedLap":1,"lastReceivedDay":1,"lastReceivedAt":{{Defaults.UtcNowUnixSeconds}}},{"masterLoginBonusId":{{Player.EverydayLoginBonusId}},"lastReceivedLap":1,"lastReceivedDay":1,"lastReceivedAt":{{Defaults.UtcNowUnixSeconds}}}]""");

        Then("I expect the ticket, the gem balance and the lucre balance in the reward");
        var reward = body.GetProperty("reward");
        reward.GetProperty("items").GetRawText().Should().Be($$"""[{"masterItemId":{{TicketId}},"quantity":1}]""");
        reward.GetProperty("gems").GetRawText().Should().Be("""[{"chargeAmount":0,"freeAmount":2700}]""");
        reward.GetProperty("points").GetRawText().Should().Be($$"""[{"masterPointId":{{LucrePointId}},"quantity":5000}]""");
        body.ShouldContainNoNulls();
    }

    [Fact(DisplayName = "Login bonus receive should save the bonus days, the ticket, the gems and the lucre")]
    public async Task Test2()
    {
        When("I receive the login bonus");
        await ReceiveAsync();

        Then("I expect the player saved with both bonuses at day 1, one ticket, 2700 gems and 5000 lucre");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.LoginBonuses.Select(loginBonus => loginBonus.MasterLoginBonusId)
                    .SequenceEqual(new[] { Player.BeginnerLoginBonusId, Player.EverydayLoginBonusId })
                && player.LoginBonuses.All(loginBonus => loginBonus.LastReceivedLap == 1
                    && loginBonus.LastReceivedDay == 1
                    && loginBonus.LastReceivedAt == Defaults.UtcNowUnixSeconds)
                && player.Items.Single().MasterId == TicketId
                && player.Items.Single().Quantity == 1
                && player.Gems == 2700
                && player.Points.Single().Quantity == 5000)),
            Times.Once());
    }

    [Fact(DisplayName = "Login bonus receive should return nothing and save nothing when today's bonus was already received")]
    public async Task Test3()
    {
        Given("the player received day 1 of both bonuses earlier today");
        _player = _player! with
        {
            LoginBonuses =
            [
                new LoginBonusDataModel { MasterLoginBonusId = Player.BeginnerLoginBonusId, LastReceivedLap = 1, LastReceivedDay = 1, LastReceivedAt = Defaults.UtcNowUnixSeconds - 3600 },
                new LoginBonusDataModel { MasterLoginBonusId = Player.EverydayLoginBonusId, LastReceivedLap = 1, LastReceivedDay = 1, LastReceivedAt = Defaults.UtcNowUnixSeconds - 3600 },
            ],
        };

        When("I receive the login bonus");
        var response = await ReceiveAsync();

        Then("I expect no updated login bonuses and a reward whose every list is empty");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("updatedLoginBonuses").GetArrayLength().Should().Be(0);
        body.GetProperty("reward").EnumerateObject().Should().OnlyContain(field =>
            field.Value.ValueKind == JsonValueKind.Array && field.Value.GetArrayLength() == 0);

        Then("I expect nothing to have been saved");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Login bonus receive should give day 2 on a later day, its gems added to the gems kept from day 1")]
    public async Task Test4()
    {
        Given("the player received day 1 yesterday and kept its 2700 gems");
        _player = _player! with
        {
            LoginBonuses = [new LoginBonusDataModel { MasterLoginBonusId = Player.BeginnerLoginBonusId, LastReceivedLap = 1, LastReceivedDay = 1, LastReceivedAt = Defaults.UtcNowUnixSeconds - 86400 }],
            Gems = 2700,
        };

        When("I receive the login bonus");
        var response = await ReceiveAsync();

        Then("I expect day 2 with the new gem balance and no items");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("updatedLoginBonuses")[0].GetProperty("lastReceivedDay").GetInt32().Should().Be(2);
        body.GetProperty("reward").GetProperty("gems").GetRawText().Should().Be("""[{"chargeAmount":0,"freeAmount":2800}]""");
        body.GetProperty("reward").GetProperty("items").GetArrayLength().Should().Be(0);
    }

    [Fact(DisplayName = "Login bonus receive should save the region that a region-tagged client puts before the path")]
    public async Task Test5()
    {
        When("a client patched for Europe receives the login bonus");
        var response = await ReceiveAsync("/eu/api/loginbonus/receive");

        Then("I expect the bonus received and the player saved in Europe");
        response.ShouldBeOk();
        _player!.Region.Should().Be("eu");
    }

    [Theory(DisplayName = "Login bonus receive should start the next bonus day at 4 am in the saved region, for ")]
    [InlineData("a player in Europe, whose day changed at 04:00 UTC", "eu", 1)]
    [InlineData("a player with no saved region, in the Americas until noon UTC", null, 0)]
    public async Task Test6(string _, string? region, int expectedUpdated)
    {
        Given("the player received day 1 at 03:00 UTC today");
        var receivedAt = new DateTimeOffset(Defaults.UtcNow.UtcDateTime.Date.AddHours(3), TimeSpan.Zero).ToUnixTimeSeconds();
        _player = _player! with
        {
            Region = region,
            LoginBonuses = [new LoginBonusDataModel { MasterLoginBonusId = Player.BeginnerLoginBonusId, LastReceivedLap = 1, LastReceivedDay = 1, LastReceivedAt = receivedAt }],
        };

        When("an untagged client receives the login bonus at 09:30 UTC");
        var response = await ReceiveAsync();

        Then("I expect day 2 only where the day has changed");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("updatedLoginBonuses").EnumerateArray()
            .Count(loginBonus => loginBonus.GetProperty("masterLoginBonusId").GetInt64() == Player.BeginnerLoginBonusId)
            .Should().Be(expectedUpdated);
    }

    #region Helpers

    private Task<HttpResponseMessage> ReceiveAsync(string path = "/api/loginbonus/receive") =>
        _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

    #endregion
}
