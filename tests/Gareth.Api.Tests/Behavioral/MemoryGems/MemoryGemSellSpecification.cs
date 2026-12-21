using Gareth.Api.MemoryGems;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Characters;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;
using static Gareth.Api.Tests.Common.TestMemoryGemMasterData;

namespace Gareth.Api.Tests.Behavioral.MemoryGems;

public class MemoryGemSellSpecification : IClassFixture<WebApplicationFactoryFixture>
{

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
            Gem("m00000001", EpisodeGemId),
            Gem("m00000002", SelfOnlyGemId, 26, 2, 1),
            Gem("m00000003", OtherEpisodeGemId),
        ],
        MemoryGemSequence = 3,
        Points = [Balance(LucreId, 1_000)],
    };

    private readonly TestMemoryGemSellRequestViewModel _request = new()
    {
        MemoryGemIds = ["m00000001", "m00000002"],
        Hdr = Defaults.Hdr,
    };

    public MemoryGemSellSpecification(WebApplicationFactoryFixture webApplicationFactory)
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
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 3, 0));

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

    [Fact(DisplayName = "Memory gem sell should remove the gems and give lucre by rarity, and return the new lucre total")]
    public async Task Test1()
    {
        When("I sell a star three gem and a star four gem");
        var response = await SellAsync();

        Then("I expect 900 and 1,000 lucre added to the 1,000 held, and only the third gem left");
        var body = await response.ReadGameContentAsAsync<MemoryGemSellResponseViewModel>();
        body.Reward.Points.Should().Equal(new PointStructViewModel(LucreId, 2_900));
        _player.MemoryGems.Should().ContainSingle().Which.MemoryGemId.Should().Be("m00000003");
    }

    [Theory(DisplayName = "Memory gem sell should return bad request and save nothing when a gem is ")]
    [InlineData("locked", true, "", "MemoryGemLocked", "The memory gem is locked. Unlock it first.", "Memory gem m00000002 is locked.")]
    [InlineData("worn", false, StarterRoster.AvatarCharacterId, "MemoryGemWorn", "A character wears this memory gem. Take it off first.", "Character c00000001 wears memory gem m00000002.")]
    public async Task Test2(string _, bool isLocked, string characterId, string expectedError, string expectedTitle, string expectedDetail)
    {
        Given("the second gem locked or worn");
        _player = _player with
        {
            MemoryGems = [.. _player.MemoryGems.Select(gem => gem.MemoryGemId == "m00000002" ? gem with { IsLocked = isLocked, CharacterId = characterId } : gem)],
        };

        When("I sell it");
        var response = await SellAsync();

        Then("I expect the following error, and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedTitle, expectedDetail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Memory gem sell should return bad request and save nothing when the player ")]
    [InlineData("names a gem they do not have", "m00000099", "MemoryGemNotFound", "The player does not have this memory gem.", "The player has no memory gem m00000099.")]
    [InlineData("sells more gems than the game allows at once", "m00000003", "MemoryGemSelectionTooLarge", "Too many memory gems were chosen at once.", "4 memory gems were chosen; at most 3 can be sold at once.")]
    public async Task Test3(string _, string extraId, string expectedError, string expectedTitle, string expectedDetail)
    {
        Given("a fourth gem, and the request naming every gem and one more");
        _player = _player with { MemoryGems = [.. _player.MemoryGems, Gem("m00000004", EpisodeGemId)] };
        _request.MemoryGemIds = extraId == "m00000003" ? ["m00000001", "m00000002", "m00000003", "m00000004"] : ["m00000001", extraId];

        When("I sell them");
        var response = await SellAsync();

        Then("I expect the following error, and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedTitle, expectedDetail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    #region Helpers

    private Task<HttpResponseMessage> SellAsync() =>
        _httpClient.PostGameAsync("/api/memorygem/sell", _request, Defaults.PlayerId);

    #endregion
}
