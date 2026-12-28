using Gareth.Api.Tests.TestModels.MemoryGems;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestMemoryGemMasterData;

namespace Gareth.Api.Tests.Behavioral.MemoryGems;

public class MemoryGemRefineSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string MemoryGemId = "m00000001";

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        MemoryGems = [Gem(MemoryGemId, EpisodeGemId)],
        MemoryGemSequence = 1,
        Items = [Balance(SeedId, 10), Balance(LeafId, 2)],
        Points = [Balance(LucreId, 1_000)],
    };

    private readonly TestMemoryGemRefineRequestViewModel _request = new()
    {
        MemoryGemId = MemoryGemId,
        Items = [new(SeedId, 3)],
        Hdr = Defaults.Hdr,
    };

    public MemoryGemRefineSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpMemoryGems();

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Memory gem refine should add the seeds' exp, raise the level, take one lucre per exp point, and return the new totals")]
    public async Task Test1()
    {
        When("I refine a new gem with three seeds of 16 exp");
        var response = await RefineAsync();

        Then("I expect 48 exp at level 2, 7 seeds left and 952 lucre");
        await response.ShouldBeOkWithGameResponseAsync(new TestMemoryGemRefineResponseViewModel
        {
            Code = 0,
            MemoryGem = new TestMemoryGemViewModel
            {
                MemoryGemId = MemoryGemId,
                MasterMemoryGemId = EpisodeGemId,
                Exp = 48,
                Level = 2,
                LimitBreakCount = 0,
                CharacterId = string.Empty,
                IsLocked = false,
                RegisteredAt = Defaults.RegisteredAtUnixSeconds,
            },
            Items = [new TestItemViewModel { MasterItemId = SeedId, Quantity = 7 }],
            Point = new TestPointViewModel { MasterPointId = LucreId, Quantity = 952 },
            SuccessStatus = 0,
            Missions = [],
        });
        _player.MemoryGems.Should().ContainSingle().Which.Should().Match<MemoryGemDataModel>(gem => gem.Exp == 48 && gem.Level == 2);
    }

    [Fact(DisplayName = "Memory gem refine should charge each exp point at the cost of the level the gem is at when it gains it")]
    public async Task Test2()
    {
        Given("a gem limit broken once, at level 3 with 70 exp");
        _player = _player with { MemoryGems = [Gem(MemoryGemId, EpisodeGemId, 70, 3, 1)] };
        _request.Items = [new(LeafId, 1)];

        When("I refine it with a leaf of 80 exp");
        var response = await RefineAsync();

        Then("I expect level 4 with 150 exp, for 30 lucre at level 3 and 100 at level 4");
        var body = await response.ReadGameContentAsAsync<TestMemoryGemRefineResponseViewModel>();
        body.MemoryGem.Should().Be(new TestMemoryGemViewModel
        {
            MemoryGemId = MemoryGemId,
            MasterMemoryGemId = EpisodeGemId,
            Exp = 150,
            Level = 4,
            LimitBreakCount = 1,
            CharacterId = string.Empty,
            IsLocked = false,
            RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        });
        body.Point.Should().Be(new TestPointViewModel { MasterPointId = LucreId, Quantity = 870 });
    }

    [Fact(DisplayName = "Memory gem refine should stop the exp at the level cap of the gem's limit break, and charge only the exp kept")]
    public async Task Test3()
    {
        Given("a gem with no limit break, at level 3 with 70 exp, which caps at level 4 (100 exp)");
        _player = _player with { MemoryGems = [Gem(MemoryGemId, EpisodeGemId, 70, 3)] };
        _request.Items = [new(LeafId, 1)];

        When("I refine it with a leaf of 80 exp");
        var response = await RefineAsync();

        Then("I expect level 4 with 100 exp, the leaf used and 30 lucre taken");
        var body = await response.ReadGameContentAsAsync<TestMemoryGemRefineResponseViewModel>();
        body.MemoryGem.Should().Be(new TestMemoryGemViewModel
        {
            MemoryGemId = MemoryGemId,
            MasterMemoryGemId = EpisodeGemId,
            Exp = 100,
            Level = 4,
            LimitBreakCount = 0,
            CharacterId = string.Empty,
            IsLocked = false,
            RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        });
        body.Items.Should().Equal(new TestItemViewModel { MasterItemId = LeafId, Quantity = 1 });
        body.Point.Should().Be(new TestPointViewModel { MasterPointId = LucreId, Quantity = 970 });
    }

    [Theory(DisplayName = "Memory gem refine should return bad request and save nothing when the player ")]
    [InlineData("has too few seeds", 11, 1_000, SeedId, "ItemsInsufficient", "The player does not have enough of these items.", null)]
    [InlineData("has too little lucre", 3, 47, SeedId, "LucreInsufficient", "The player does not have enough lucre.", null)]
    [InlineData("uses no items", 0, 1_000, SeedId, "MemoryGemExpItemsInvalid", "A refine needs memory gem exp items, and at least one of each kind it names.", null)]
    [InlineData("uses another item", 1, 1_000, 1050001L, "MemoryGemExpItemsInvalid", "A refine needs memory gem exp items, and at least one of each kind it names.", null)]
    public async Task Test4(string _, int quantity, int lucre, long itemId, string expectedError, string expectedTitle, string? expectedDetail)
    {
        Given("what the player has and uses");
        _player = _player with { Points = [Balance(LucreId, lucre)] };
        _request.Items = [new(itemId, quantity)];

        When("I refine the gem");
        var response = await RefineAsync();

        Then("I expect the following error, and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedTitle, expectedDetail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Memory gem refine should return bad request and save nothing when the gem ")]
    [InlineData("is not the player's", "m00000099", 0, 1, "MemoryGemNotFound", "The player does not have this memory gem.", "The player has no memory gem m00000099.")]
    [InlineData("is at its level cap", MemoryGemId, 100, 4, "MemoryGemLevelAtMaximum", "This memory gem is already at its highest level.", "Memory gem m00000001 is at level 4 of 4.")]
    public async Task Test5(string _, string memoryGemId, int exp, int level, string expectedError, string expectedTitle, string expectedDetail)
    {
        Given("the gem");
        _player = _player with { MemoryGems = [Gem(MemoryGemId, EpisodeGemId, exp, level)] };
        _request.MemoryGemId = memoryGemId;

        When("I refine it");
        var response = await RefineAsync();

        Then("I expect the following error, and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedTitle, expectedDetail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Memory gem refine should count the refine toward the gem refine missions and send their new progress")]
    public async Task Test6()
    {
        Given("a mission to refine gems three times");
        _masterDataProviderMock.SetUpMissionList();

        When("I refine a gem");
        var response = await RefineAsync();

        Then("I expect the mission at one of three");
        var body = await response.ReadGameContentAsAsync<TestMemoryGemRefineResponseViewModel>();
        body.Missions.Should().Contain(
            new TestMissionViewModel { MasterMissionId = TestMissionMasterData.RefineMemoryGemMissionId, Progress = 1, Status = 1 });
    }

    #region Helpers

    private Task<HttpResponseMessage> RefineAsync() =>
        _httpClient.PostGameAsync("/api/memorygem/refine", _request, Defaults.PlayerId);

    #endregion
}
