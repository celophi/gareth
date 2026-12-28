using System.Net;
using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminSendAccountGiftSpecification : IDisposable
{
    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;
    private readonly HttpClient _httpClient;
    private PlayerDataModel _player = new() { Number = 1, RegisteredAt = Defaults.RegisteredAtUnixSeconds, Gems = 50 };

    public AdminSendAccountGiftSpecification()
    {
        _databaseMock = _context.Mock<IGameDatabaseProvider>();
        _databaseMock.Setup(a => a.GetPlayerByNumberAsync(1)).ReturnsAsync(() => _player);
        _databaseMock.Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Returns((PlayerDataModel saved) =>
            {
                _player = saved;
                return Task.FromResult(DocumentSave.Saved);
            });

        var masterDataMock = _context.Mock<IMasterDataProvider>();
        masterDataMock.Setup(a => a.InventoryItems).Returns([]);
        masterDataMock.Setup(a => a.ObtainableCharacters).Returns([new ObtainableMasterInfo(600210302001, "Angela", 4, ReleaseWindow.Always)]);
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

    [Fact(DisplayName = "Admin send account gift should put crystals in the player's gift box, and not in their balance")]
    public async Task Test1()
    {
        When("I send 3000 crystals");
        var response = await SendAsync(HttpMethod.Post, "/admin/accounts/1000001/gifts", new TestGiftSending
        {
            Kind = "SpiritCrystals",
            ItemId = 0,
            Count = 3000,
            MasterReasonId = 430000560000,
        });

        Then("I expect one gift with the chosen reason, waiting to be collected");
        await response.ShouldBeOkWithResponseAsync(new TestGiftDelivery { SentCount = 1, MissedUserIds = [] });
        var gift = _player.Gifts.Should().ContainSingle().Subject;
        gift.RewardType.Should().Be(1);
        gift.ItemCount.Should().Be(3000);
        gift.MasterReasonId.Should().Be(430000560000);
        _player.Gems.Should().Be(50);
    }

    [Fact(DisplayName = "Admin send account gift should send allies one by one, so a full box takes as many as fit")]
    public async Task Test2()
    {
        When("I send two of an ally");
        var response = await SendAsync(HttpMethod.Post, "/admin/accounts/1000001/gifts", new TestGiftSending
        {
            Kind = "Ally",
            ItemId = 600210302001,
            Count = 2,
            MasterReasonId = 430000000002,
        });

        Then("I expect two gifts of one");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        _player.Gifts.Select(gift => (gift.RewardType, gift.ItemId, gift.ItemCount)).Should().Equal((3, 600210302001, 1), (3, 600210302001, 1));
    }

    [Theory(DisplayName = "Admin send account gift should refuse ")]
    [InlineData("an ally the game does not have", "Ally", 123, 1, 430000000002, "GiftNotOffered",
        "This is not something the server can send on the date the game shows.", null)]
    [InlineData("more of an ally than ten", "Ally", 600210302001, 11, 430000000002, "GiftCountInvalid",
        "This is not a number of them the server can send at once.", "Send from 1 to 10 of this at once.")]
    [InlineData("a reason of the game's own", "SpiritCrystals", 0, 1, 430000540000, "GiftReasonInvalid",
        "This is not a reason the server can give for a gift.", null)]
    public async Task Test3(string _, string kind, long itemId, int count, long reasonId, string expectedType, string expectedTitle, string? expectedDetail)
    {
        When("I send it");
        var response = await SendAsync(HttpMethod.Post, "/admin/accounts/1000001/gifts", new TestGiftSending
        {
            Kind = kind,
            ItemId = itemId,
            Count = count,
            MasterReasonId = reasonId,
        });

        Then("I expect it refused, and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedType, expectedTitle, expectedDetail);
        _databaseMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Admin send account gift should not find ")]
    [InlineData("a player who does not exist", 1000099)]
    [InlineData("a number that is not a user id", 5)]
    public async Task Test4(string _, long userId)
    {
        When("I send crystals to them");
        var response = await SendAsync(HttpMethod.Post, $"/admin/accounts/{userId}/gifts", new TestGiftSending
        {
            Kind = "SpiritCrystals",
            ItemId = 0,
            Count = 1,
            MasterReasonId = 430000000002,
        });

        Then("I expect not found");
        response.ShouldHaveStatusCode(HttpStatusCode.NotFound);
    }
}
