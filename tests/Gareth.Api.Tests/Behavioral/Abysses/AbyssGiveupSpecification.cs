using Gareth.Api.Tests.TestModels.Abysses;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Abysses;

public class AbyssGiveupSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long AbyssId = 900100000002;
    private const long EpisodeId = 200000041010;
    private const long Floor10Id = 210041010110;
    private const long Floor12Id = 210041010112;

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

    public AbyssGiveupSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Abyss giveup should send the run back at the last checkpoint with the allies freed")]
    public async Task Test1()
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
        await response.ShouldBeOkWithGameResponseAsync(new TestAbyssGiveupResponseViewModel
        {
            Code = 0,
            Abyss = new TestAbyssViewModel
            {
                MasterAbyssId = AbyssId,
                IsChallenging = false,
                IsSectionStarted = false,
                ClearedSectionQuestNumber = 1,
                BossDamage = 0,
                QuestStage = 1,
                MaxMasterQuestChapterId = Floor12Id,
                CursorMasterQuestChapterId = Floor10Id,
                AbyssStartedAt = Defaults.UtcNowUnixSeconds,
            },
            AbyssCharacters = [],
        });
    }

    [Fact(DisplayName = "Abyss giveup should refuse an abyss that doesn't exist")]
    public async Task Test2()
    {
        Given("an abyss that doesn't exist");
        _request.MasterAbyssId = 900199999999;

        When("I call it");
        var response = await PostAsync("/api/abyss/giveup");

        Then("I expect the abyss not found");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AbyssNotFound", "This abyss does not exist or is not open.", "Abyss 900199999999 doesn't exist or isn't open.");
    }

    #region Helpers

    private static AbyssDataModel Abyss() => new() { MasterAbyssId = AbyssId, QuestStage = 1 };

    private Task<HttpResponseMessage> PostAsync(string path) => _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

    #endregion
}
