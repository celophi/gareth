using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminSendGiftToEveryoneSpecification : IDisposable
{
    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;
    private readonly HttpClient _httpClient;
    private readonly List<PlayerDataModel> _saved = [];

    public AdminSendGiftToEveryoneSpecification()
    {
        _databaseMock = _context.Mock<IGameDatabaseProvider>();
        _databaseMock.Setup(a => a.ListPlayerNamesAsync()).ReturnsAsync(
        [
            new PlayerDataModel { Number = 1, Name = "Quilta" },
            new PlayerDataModel { Number = 2, Name = "Quilto" },
            new PlayerDataModel { Number = 3, Name = "Riesz" },
        ]);
        _databaseMock.Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync((long number) => new PlayerDataModel { Number = number, RegisteredAt = Defaults.RegisteredAtUnixSeconds });
        _databaseMock.Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Returns((PlayerDataModel saved) =>
            {
                _saved.Add(saved);
                return Task.FromResult(DocumentSave.Saved);
            });

        var masterDataMock = _context.Mock<IMasterDataProvider>();
        masterDataMock.Setup(a => a.InventoryItems).Returns([]);
        masterDataMock.Setup(a => a.ObtainableCharacters).Returns([]);
        masterDataMock.Setup(a => a.ObtainableMemoryGems).Returns([]);
        _httpClient = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body, body.GetType()) };
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        return await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Admin send gift to everyone should put the gift in every player's gift box")]
    public async Task Test1()
    {
        When("I send everyone 300 crystals");
        var response = await SendAsync(HttpMethod.Post, "/admin/gifts", new TestGiftSending
        {
            Kind = "SpiritCrystals",
            ItemId = 0,
            Count = 300,
            MasterReasonId = 430000900001,
        });

        Then("I expect all three players to have it");
        await response.ShouldBeOkWithResponseAsync(new TestGiftDelivery { SentCount = 3, MissedUserIds = [] });
        _saved.Select(player => (player.Number, player.Gifts.Single().ItemCount)).Should().Equal((1, 300), (2, 300), (3, 300));
    }

    [Fact(DisplayName = "Admin send gift to everyone should reach the others and name the player it could not save")]
    public async Task Test2()
    {
        Given("a second player whose saves always lose to another one");
        _databaseMock.Setup(a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Number == 2))).ReturnsAsync(DocumentSave.Conflict);

        When("I send everyone 300 crystals");
        var response = await SendAsync(HttpMethod.Post, "/admin/gifts", new TestGiftSending
        {
            Kind = "SpiritCrystals",
            ItemId = 0,
            Count = 300,
            MasterReasonId = 430000900001,
        });

        Then("I expect the other two to have it, and the second named");
        await response.ShouldBeOkWithResponseAsync(new TestGiftDelivery { SentCount = 2, MissedUserIds = [1000002] });
        _saved.Select(player => player.Number).Should().Equal(1, 3);
    }

    [Fact(DisplayName = "Admin send gift to everyone should refuse a gift it cannot send before it reaches anyone")]
    public async Task Test3()
    {
        When("I send everyone no crystals at all");
        var response = await SendAsync(HttpMethod.Post, "/admin/gifts", new TestGiftSending
        {
            Kind = "SpiritCrystals",
            ItemId = 0,
            Count = 0,
            MasterReasonId = 430000900001,
        });

        Then("I expect it refused, and nobody's save touched");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "GiftCountInvalid", "This is not a number of them the server can send at once.", "Send from 1 to 1000000 of this at once.");
        _databaseMock.Verify(a => a.GetPlayerByNumberAsync(It.IsAny<long>()), Times.Never());
    }
}
