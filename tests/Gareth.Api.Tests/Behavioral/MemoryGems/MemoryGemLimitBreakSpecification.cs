using Gareth.Api.Protocol;
using Gareth.Api.MemoryGems;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Characters;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;
using static Gareth.Api.Tests.Common.TestMemoryGemMasterData;

namespace Gareth.Api.Tests.Behavioral.MemoryGems;

public class MemoryGemLimitBreakSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string TargetId = "m00000001";
    private const string CopyId = "m00000002";
    private const string MaterialId = "m00000003";
    private const string OtherGemId = "m00000004";
    private const string SelfOnlyId = "m00000005";
    private const string SelfOnlyCopyId = "m00000006";
    private const string StarFourMaterialId = "m00000007";

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        MemoryGems =
        [
            Gem(TargetId, EpisodeGemId, 70, 3),
            Gem(CopyId, EpisodeGemId),
            Gem(MaterialId, MaterialGemId),
            Gem(OtherGemId, OtherEpisodeGemId),
            Gem(SelfOnlyId, SelfOnlyGemId),
            Gem(SelfOnlyCopyId, SelfOnlyGemId),
            Gem(StarFourMaterialId, StarFourMaterialGemId),
        ],
        MemoryGemSequence = 7,
        Points = [Balance(LucreId, 20_000)],
    };

    private readonly TestMemoryGemLimitBreakRequestViewModel _request = new()
    {
        MemoryGemId = TargetId,
        MemoryGemIds = [CopyId, MaterialId],
        Hdr = Defaults.Hdr,
    };

    public MemoryGemLimitBreakSpecification(WebApplicationFactoryFixture webApplicationFactory)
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
        _masterDataProviderMock.SetUpMemoryGems();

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

    [Fact(DisplayName = "Memory gem limit break should eat a copy and a material gem of the same rarity, add two limit breaks, and take 5,000 lucre for each")]
    public async Task Test1()
    {
        When("I limit break the gem with a copy of itself and a material gem");
        var response = await LimitBreakAsync();

        Then("I expect two limit breaks, the level kept, 10,000 lucre left, and both materials gone");
        await response.ShouldBeOkWithGameResponseAsync(new MemoryGemLimitBreakResponseViewModel(
            0,
            new MemoryGemStructViewModel(TargetId, EpisodeGemId, 70, 3, 2, string.Empty, false, Defaults.RegisteredAtGameTime),
            new PointStructViewModel(LucreId, 10_000),
            []));
        _player.MemoryGems.Select(gem => gem.MemoryGemId).Should().NotContain([CopyId, MaterialId]).And.HaveCount(5);
    }

    [Fact(DisplayName = "Memory gem limit break should let a gem that names itself as its material eat a copy of itself")]
    public async Task Test2()
    {
        Given("a star four gem that only takes copies of itself");
        _request.MemoryGemId = SelfOnlyId;
        _request.MemoryGemIds = [SelfOnlyCopyId];

        When("I limit break it with its copy");
        var response = await LimitBreakAsync();

        Then("I expect one limit break");
        var body = await response.ReadGameContentAsAsync<MemoryGemLimitBreakResponseViewModel>();
        body.MemoryGem.LimitBreakCount.Should().Be(1);
    }

    [Theory(DisplayName = "Memory gem limit break should return bad request and save nothing when ")]
    [InlineData("the material is another kind of gem", TargetId, OtherGemId, "MemoryGemMaterialsInvalid", "This memory gem cannot be limit broken with these memory gems.", "Memory gem m00000004 (4001110002) cannot limit break memory gem 4001110001.")]
    [InlineData("the material gem is of another rarity", TargetId, StarFourMaterialId, "MemoryGemMaterialsInvalid", "This memory gem cannot be limit broken with these memory gems.", "Memory gem m00000007 (4001112001) cannot limit break memory gem 4001110001.")]
    [InlineData("a gem that only takes copies is given a material gem", SelfOnlyId, StarFourMaterialId, "MemoryGemMaterialsInvalid", "This memory gem cannot be limit broken with these memory gems.", "Memory gem m00000007 (4001112001) cannot limit break memory gem 4001010001.")]
    [InlineData("the gem would eat itself", TargetId, TargetId, "MemoryGemMaterialsInvalid", "This memory gem cannot be limit broken with these memory gems.", "Memory gem m00000001 needs other memory gems, each named once.")]
    [InlineData("the material is not the player's", TargetId, "m00000099", "MemoryGemNotFound", "The player does not have this memory gem.", "The player has no memory gem m00000099.")]
    public async Task Test3(string _, string memoryGemId, string materialId, string expectedError, string expectedTitle, string expectedDetail)
    {
        Given("the gem and its material");
        _request.MemoryGemId = memoryGemId;
        _request.MemoryGemIds = [materialId];

        When("I limit break it");
        var response = await LimitBreakAsync();

        Then("I expect the following error, and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedTitle, expectedDetail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Memory gem limit break should return bad request and save nothing when the material is ")]
    [InlineData("locked", true, "", "MemoryGemLocked", "The memory gem is locked. Unlock it first.", "Memory gem m00000002 is locked.")]
    [InlineData("worn", false, StarterRoster.AvatarCharacterId, "MemoryGemWorn", "A character wears this memory gem. Take it off first.", "Character c00000001 wears memory gem m00000002.")]
    public async Task Test4(string _, bool isLocked, string characterId, string expectedError, string expectedTitle, string expectedDetail)
    {
        Given("the copy locked or worn");
        _player = _player with
        {
            MemoryGems = [.. _player.MemoryGems.Select(gem => gem.MemoryGemId == CopyId ? gem with { IsLocked = isLocked, CharacterId = characterId } : gem)],
        };
        _request.MemoryGemIds = [CopyId];

        When("I limit break with it");
        var response = await LimitBreakAsync();

        Then("I expect the following error, and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedTitle, expectedDetail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Memory gem limit break should return bad request and save nothing when the gem ")]
    [InlineData("has four limit breaks", 4, 20_000, "MemoryGemLimitBreakAtMaximum", "This memory gem is already at its highest limit break.", "Memory gem m00000001 has 4 limit breaks.")]
    [InlineData("would pass four limit breaks", 3, 20_000, "MemoryGemMaterialsInvalid", "This memory gem cannot be limit broken with these memory gems.", "Memory gem m00000001 has 3 limit breaks and cannot take 2 more.")]
    [InlineData("costs more lucre than the player has", 0, 9_999, "LucreInsufficient", "The player does not have enough lucre.", null)]
    public async Task Test5(string _, int limitBreakCount, int lucre, string expectedError, string expectedTitle, string? expectedDetail)
    {
        Given("the gem's limit breaks and the player's lucre");
        _player = _player with
        {
            MemoryGems = [.. _player.MemoryGems.Select(gem => gem.MemoryGemId == TargetId ? gem with { LimitBreakCount = limitBreakCount } : gem)],
            Points = [Balance(LucreId, lucre)],
        };

        When("I limit break it with two gems");
        var response = await LimitBreakAsync();

        Then("I expect the following error, and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedTitle, expectedDetail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    #region Helpers

    private Task<HttpResponseMessage> LimitBreakAsync() =>
        _httpClient.PostGameAsync("/api/memorygem/limitbreak", _request, Defaults.PlayerId);

    #endregion
}
