using Gareth.Api.Tests.TestModels.MemoryGems;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestMemoryGemMasterData;

namespace Gareth.Api.Tests.Behavioral.MemoryGems;

public class MemoryGemSetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        MemoryGems =
        [
            Gem("m00000001", EpisodeGemId),
            Gem("m00000002", SelfOnlyGemId, 26, 2, 1),
            Gem("m00000003", OtherEpisodeGemId),
        ],
        MemoryGemSequence = 3,
        Points = [Balance(LucreId, 1_000)],
    };

    private readonly TestMemoryGemSetsRequestViewModel _request = new()
    {
        MemoryGemId = "m00000001",
        IsLocked = true,
        Hdr = Defaults.Hdr,
    };

    public MemoryGemSetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpMemoryGems();
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 3, 0));

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Memory gem sets should lock the gem, save it, and return it")]
    public async Task Test1()
    {
        When("I lock the first gem");
        var response = await SetAsync();

        Then("I expect it locked");
        await response.ShouldBeOkWithGameResponseAsync(new TestMemoryGemSetsResponseViewModel
        {
            Code = 0,
            MemoryGem = new TestMemoryGemViewModel
            {
                MemoryGemId = "m00000001",
                MasterMemoryGemId = EpisodeGemId,
                Exp = 0,
                Level = 1,
                LimitBreakCount = 0,
                CharacterId = string.Empty,
                IsLocked = true,
                RegisteredAt = Defaults.RegisteredAtUnixSeconds,
            },
        });
        _player.MemoryGems[0].IsLocked.Should().BeTrue();
    }

    [Fact(DisplayName = "Memory gem sets should unlock a locked gem")]
    public async Task Test2()
    {
        Given("the first gem locked");
        _player = _player with { MemoryGems = [_player.MemoryGems[0] with { IsLocked = true }, .. _player.MemoryGems.Skip(1)] };
        _request.IsLocked = false;

        When("I unlock it");
        var response = await SetAsync();

        Then("I expect it unlocked");
        response.ShouldBeOk();
        _player.MemoryGems[0].IsLocked.Should().BeFalse();
    }

    [Fact(DisplayName = "Memory gem sets should return bad request and save nothing when the gem is not the player's")]
    public async Task Test3()
    {
        Given("a gem the player does not have");
        _request.MemoryGemId = "m00000099";

        When("I lock it");
        var response = await SetAsync();

        Then("I expect the following error, and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "MemoryGemNotFound", "The player does not have this memory gem.", "The player has no memory gem m00000099.");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    #region Helpers

    private Task<HttpResponseMessage> SetAsync() =>
        _httpClient.PostGameAsync("/api/memorygem/sets", _request, Defaults.PlayerId);

    #endregion
}
