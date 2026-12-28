using Gareth.Api.ErrorHandling;
using Gareth.Api.Tests.TestModels.Equipments;
using Gareth.Api.Tests.TestModels.ErrorHandling;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestEquipmentMasterData;

namespace Gareth.Api.Tests.Behavioral.Protocol;

public class PlayerTurnSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<Domain.Providers.MasterData.IMasterDataProvider> _masterDataProviderMock;

    private readonly TaskCompletionSource _firstLoadStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _firstLoadReleased = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _pauseFirstLoad;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Equipments =
        [
            new() { EquipmentId = "e00000001", Rarity = 2 },
            new() { EquipmentId = "e00000002", Rarity = 2 },
        ],
        EquipmentSequence = 2,
    };

    public PlayerTurnSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .Returns(async () =>
            {
                var player = _player;
                if (_pauseFirstLoad)
                {
                    _pauseFirstLoad = false;
                    _firstLoadStarted.SetResult();
                    await _firstLoadReleased.Task;
                }

                return player;
            });
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .ReturnsAsync((PlayerDataModel player) =>
            {
                if (player.Version != _player.Version)
                {
                    return DocumentSave.Conflict;
                }

                _player = player with { Version = player.Version + 1 };

                return DocumentSave.Saved;
            });

        _masterDataProviderMock = webApplicationFactory.Mock<Domain.Providers.MasterData.IMasterDataProvider>();
        _masterDataProviderMock.SetUpEquipmentLevels();

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Two game requests should both keep their change when one player sends them at the same time")]
    public async Task Test1()
    {
        Given("a first sale paused while it reads the player, and a second sale sent meanwhile");
        _pauseFirstLoad = true;
        var first = SellAsync("e00000001");
        await _firstLoadStarted.Task.WaitAsync(Deadline, TestContext.Current.CancellationToken);
        var second = SellAsync("e00000002");

        When("the first sale goes on");
        var responses = await LetTheFirstGoOnAsync(first, second);

        Then("I expect both to succeed");
        responses.Should().AllSatisfy(response => response.ShouldBeOk());

        Then("I expect neither piece to be left, and both to be paid for");
        _player.Equipments.Should().BeEmpty();
        _player.Points.Should().Equal(Balance(LucreId, 400));
    }

    [Fact(DisplayName = "A game request should be answered when the one before it failed")]
    public async Task Test2()
    {
        Given("a request that failed");
        (await (await _httpClient.PostGameAsync("/api/equipment/sets", new TestEquipmentSetsRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId))
            .ReadGameContentAsAsync<TestClientErrorResponseViewModel>()).Code.Should().Be(ClientErrorCodes.Common);

        When("I send the next one");
        var response = await SellAsync("e00000001");

        Then("I expect it to succeed");
        response.ShouldBeOk();
    }

    #region Helpers

    private Task<HttpResponseMessage[]> LetTheFirstGoOnAsync(Task<HttpResponseMessage> first, Task<HttpResponseMessage> second)
    {
        _firstLoadReleased.SetResult();

        return Task.WhenAll(first, second).WaitAsync(Deadline, TestContext.Current.CancellationToken);
    }

    private Task<HttpResponseMessage> SellAsync(string equipmentId) =>
        _httpClient.PostGameAsync(
            "/api/equipment/sell", new TestEquipmentSellRequestViewModel { EquipmentIds = [equipmentId], Hdr = Defaults.Hdr }, Defaults.PlayerId);

    #endregion
}
