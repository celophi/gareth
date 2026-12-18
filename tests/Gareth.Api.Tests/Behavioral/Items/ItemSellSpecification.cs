using Gareth.Api.Items;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;
using static Gareth.Api.Tests.Common.TestEquipmentMasterData;

namespace Gareth.Api.Tests.Behavioral.Items;

public class ItemSellSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long CopperId = 1044001;
    private const long TicketId = 1080002;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private readonly PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Items = [Balance(CopperId, 5), Balance(TicketId, 2)],
        Points = [Balance(LucreId, 910)],
    };

    private readonly TestItemSellRequestViewModel _request = new() { Item = new(CopperId, 3), Hdr = Defaults.Hdr };

    public ItemSellSpecification(WebApplicationFactoryFixture webApplicationFactory)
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
            .Setup(a => a.ItemPriceOf(It.IsAny<long>()))
            .Returns((long itemId) => itemId == CopperId ? 50 : 0);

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

    [Fact(DisplayName = "Item sell should take the items, pay their price for each one, and return the player's new totals")]
    public async Task Test1()
    {
        When("I sell three of five items of 50 lucre");
        var response = await SellAsync();

        Then("I expect two to be left and 150 more lucre");
        await response.ShouldBeOkWithGameResponseAsync(new ItemSellResponseViewModel(
            0,
            RewardStructViewModel.Empty with { Items = [new(CopperId, 2)], Points = [new(LucreId, 1060)] }));

        Then("I expect the player to have been saved once, with both");
        var expected = _player with
        {
            Items = [Balance(CopperId, 2), Balance(TicketId, 2)],
            Points = [Balance(LucreId, 1060)],
        };
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(ItShould.Be(
                expected, options => options.Including(player => player.Items).Including(player => player.Points))),
            Times.Once());
    }

    [Theory(DisplayName = "Item sell should return bad request and save nothing when the request sells ")]
    [InlineData("more than the player has", CopperId, 6, "ItemsInsufficient", "The player does not have enough of these items.")]
    [InlineData("an item without a price", TicketId, 1, "ItemNotSellable", "This item cannot be sold.")]
    [InlineData("none of the item", CopperId, 0, "ItemNotSellable", "This item cannot be sold.")]
    [InlineData("less than none of the item", CopperId, -1, "ItemNotSellable", "This item cannot be sold.")]
    public async Task Test2(string _, long itemId, int quantity, string expectedError, string expectedDetail)
    {
        Given("the request");
        _request.Item = new(itemId, quantity);

        When("I send it");
        var response = await SellAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedDetail);

        Then("I expect nothing to have been saved");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Item sell should return bad request when the request names no item")]
    public async Task Test3()
    {
        Given("a request without an item");
        _request.Item = null;

        When("I send it");
        var response = await SellAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("ItemNotSellable", "This item cannot be sold.");
    }

    #region Helpers

    private Task<HttpResponseMessage> SellAsync() =>
        _httpClient.PostGameAsync("/api/item/sell", _request, Defaults.PlayerId);

    #endregion
}
