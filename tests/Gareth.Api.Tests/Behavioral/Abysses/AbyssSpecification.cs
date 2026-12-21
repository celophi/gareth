using Gareth.Api.Protocol;
using Gareth.Api.Abysses;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Abysses;

public class AbyssSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long AbyssId = 900100000002;
    private const long EpisodeId = 200000041010;
    private const long Floor10Id = 210041010110;
    private const long Floor12Id = 210041010112;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Gems = 1000,
    };

    private readonly TestAbyssRequestViewModel _request = new() { MasterAbyssId = AbyssId, Hdr = Defaults.Hdr };

    public AbyssSpecification(WebApplicationFactoryFixture webApplicationFactory)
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
            .Setup(a => a.FindAbyss(AbyssId))
            .Returns(new AbyssMasterInfo(AbyssId, EpisodeId, 100, 10, 2, 5, 2, ReleaseWindow.Always));
        _masterDataProviderMock
            .Setup(a => a.AbyssRecoveryPriceOf(It.IsAny<int>()))
            .Returns((int sortOrder) => sortOrder * 100);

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

    [Fact(DisplayName = "Abyss start should use a try and send the run and the tries, in the game's field names, when the player has never entered")]
    public async Task Test1()
    {
        When("I enter the abyss");
        var response = await PostAsync("/api/abyss/start");

        Then("I expect a run on the first floor, at the first stage, with one try used");
        var body = await response.ReadGameJsonAsync();
        body.GetRawText().Should().Be(
            $$$"""{"code":0,"abyss":{"masterAbyssId":{{{AbyssId}}},"isChallenging":true,"isSectionStarted":true,"clearedSectionQuestNumber":0,"bossDamage":0,"questStage":1,"maxMasterQuestChapterId":0,"cursorMasterQuestChapterId":0,"abyssStartedAt":{{{Defaults.UtcNowUnixSeconds}}}},"abyssTicket":{"masterAbyssId":{{{AbyssId}}},"challengeCount":1,"recoveryChallengeCount":0,"dailyRecoveryChallengeCount":0,"lastChallengedAt":{{{Defaults.UtcNowUnixSeconds}}},"lastRecoveredAt":0}}""");

        Then("I expect it saved");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Abysses.Count == 1 && player.Abysses[0].IsChallenging && player.Abysses[0].ChallengeCount == 1)),
            Times.Once());
    }

    [Fact(DisplayName = "Abyss start should refuse a new run when both of today's tries are used")]
    public async Task Test2()
    {
        Given("two tries used today, and no run going");
        _player = _player with { Abysses = [Abyss() with { ChallengeCount = 2, LastChallengedAt = Defaults.UtcNowUnixSeconds }] };

        When("I enter the abyss");
        var response = await PostAsync("/api/abyss/start");

        Then("I expect no tries left");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AbyssNoChallengeLeft", "No tries are left for this abyss today.", $"No tries are left for abyss {AbyssId} today.");
    }

    [Theory(DisplayName = "Abyss should refuse ")]
    [InlineData("a start", "/api/abyss/start")]
    [InlineData("a retreat", "/api/abyss/giveup")]
    [InlineData("buying tries", "/api/abyss/recovery")]
    public async Task Test3(string _, string path)
    {
        Given("an abyss that doesn't exist");
        _request.MasterAbyssId = 900199999999;

        When("I call it");
        var response = await PostAsync(path);

        Then("I expect the abyss not found");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AbyssNotFound", "This abyss does not exist or is not open.", "Abyss 900199999999 doesn't exist or isn't open.");
    }

    [Fact(DisplayName = "Abyss giveup should send the run back at the last checkpoint with the allies freed")]
    public async Task Test4()
    {
        Given("a run past floor 10 with an ally used");
        _player = _player with
        {
            Abysses =
            [
                Abyss() with
                {
                    IsChallenging = true,
                    IsSectionStarted = true,
                    ClearedSectionQuestNumber = 1,
                    MaxMasterQuestChapterId = Floor12Id,
                    CursorMasterQuestChapterId = Floor12Id,
                    CheckpointMasterQuestChapterId = Floor10Id,
                    StartedAt = Defaults.UtcNowUnixSeconds,
                    ChallengeCount = 1,
                    LastChallengedAt = Defaults.UtcNowUnixSeconds,
                    Characters = [new() { CharacterId = "c00000001", MasterCharacterId = 600210204001, UseCount = 1 }],
                },
            ],
        };

        When("I retreat");
        var response = await PostAsync("/api/abyss/giveup");

        Then("I expect the run over at floor 10 and no allies in use");
        await response.ShouldBeOkWithGameResponseAsync(new AbyssGiveupResponseViewModel(
            0,
            new AbyssStructViewModel(AbyssId, false, false, 1, 0, 1, Floor12Id, Floor10Id, Defaults.UtcNowGameTime),
            []));
    }

    [Fact(DisplayName = "Abyss recovery should sell one try at the first price when the game sends no quantity")]
    public async Task Test5()
    {
        Given("both tries used today");
        _player = _player with { Abysses = [Abyss() with { ChallengeCount = 2, LastChallengedAt = Defaults.UtcNowUnixSeconds }] };

        When("I buy a try, as the game does, with a quantity of zero");
        var response = await PostAsync("/api/abyss/recovery");

        Then("I expect one try bought for 100 gems");
        await response.ShouldBeOkWithGameResponseAsync(new AbyssRecoveryResponseViewModel(
            0,
            new AbyssTicketStructViewModel(AbyssId, 2, 1, 1, Defaults.UtcNowGameTime, Defaults.UtcNowGameTime),
            new GemStructViewModel(0, 900)));
    }

    [Fact(DisplayName = "Abyss recovery should refuse a try past the daily limit")]
    public async Task Test6()
    {
        Given("five tries bought today");
        _player = _player with
        {
            Abysses = [Abyss() with { RecoveryChallengeCount = 5, DailyRecoveryChallengeCount = 5, LastRecoveredAt = Defaults.UtcNowUnixSeconds }],
        };

        When("I buy another");
        var response = await PostAsync("/api/abyss/recovery");

        Then("I expect the limit error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AbyssRecoveryLimit", "No more tries can be bought for this abyss today.", $"1 more tries would pass today's limit of 5 for abyss {AbyssId}.");
    }

    #region Helpers

    private static AbyssDataModel Abyss() => new() { MasterAbyssId = AbyssId, QuestStage = 1 };

    private Task<HttpResponseMessage> PostAsync(string path) => _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

    #endregion
}
