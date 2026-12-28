using Gareth.Api.Tests.TestModels.Abysses;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Abysses;

public class AbyssRecoverySpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long AbyssId = 900100000002;
    private const long EpisodeId = 200000041010;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Gems = 1000,
    };

    private readonly TestAbyssRequestViewModel _request = new() { MasterAbyssId = AbyssId, Hdr = Defaults.Hdr };

    public AbyssRecoverySpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.FindAbyss(AbyssId))
            .Returns(new AbyssMasterInfo(AbyssId, EpisodeId, 100, 10, 2, 5, 2, ReleaseWindow.Always));
        _masterDataProviderMock
            .Setup(a => a.AbyssRecoveryPriceOf(It.IsAny<int>()))
            .Returns((int sortOrder) => sortOrder * 100);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Abyss recovery should sell one try at the first price when the game sends no quantity")]
    public async Task Test1()
    {
        Given("both tries used today");
        _player = _player with { Abysses = [Abyss() with { ChallengeCount = 2, LastChallengedAt = Defaults.UtcNowUnixSeconds }] };

        When("I buy a try, as the game does, with a quantity of zero");
        var response = await PostAsync("/api/abyss/recovery");

        Then("I expect one try bought for 100 gems");
        await response.ShouldBeOkWithGameResponseAsync(new TestAbyssRecoveryResponseViewModel
        {
            Code = 0,
            UpdatedAbyssTicket = new TestAbyssTicketViewModel
            {
                MasterAbyssId = AbyssId,
                ChallengeCount = 2,
                RecoveryChallengeCount = 1,
                DailyRecoveryChallengeCount = 1,
                LastChallengedAt = Defaults.UtcNowUnixSeconds,
                LastRecoveredAt = Defaults.UtcNowUnixSeconds,
            },
            UpdatedGem = new TestGemViewModel { ChargeAmount = 0, FreeAmount = 900 },
        });
    }

    [Fact(DisplayName = "Abyss recovery should refuse a try past the daily limit")]
    public async Task Test2()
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

    [Fact(DisplayName = "Abyss recovery should refuse an abyss that doesn't exist")]
    public async Task Test3()
    {
        Given("an abyss that doesn't exist");
        _request.MasterAbyssId = 900199999999;

        When("I call it");
        var response = await PostAsync("/api/abyss/recovery");

        Then("I expect the abyss not found");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AbyssNotFound", "This abyss does not exist or is not open.", "Abyss 900199999999 doesn't exist or isn't open.");
    }

    #region Helpers

    private static AbyssDataModel Abyss() => new() { MasterAbyssId = AbyssId, QuestStage = 1 };

    private Task<HttpResponseMessage> PostAsync(string path) => _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

    #endregion
}
