using System.Net;
using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminSetAccountInventoryItemSpecification : IDisposable
{
    private const long SmallTomeId = 1020001;
    private const long SmallSpFillerId = 1062001;
    private const long LargeSpFillerId = 1062002;
    private const long HarvestTicketId = 1080002;
    private const long HealthSerumId = 1120001;
    private const long UnnamedItemId = 1000;
    private const long AwakeningOrbId = 1070001;

    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;
    private readonly HttpClient _client;
    private PlayerDataModel _player = new()
    {
        Number = 1,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Points = [new BalanceDataModel { MasterId = 401010001, Quantity = 250 }],
        Gems = 50,
        Items = [new BalanceDataModel { MasterId = SmallTomeId, Quantity = 40 }],
    };

    public AdminSetAccountInventoryItemSpecification()
    {
        _databaseMock = _context.Mock<IGameDatabaseProvider>();
        _databaseMock.Setup(database => database.GetPlayerByNumberAsync(1)).ReturnsAsync(() => _player);
        _databaseMock.Setup(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Returns((PlayerDataModel saved) =>
            {
                _player = saved;
                return Task.FromResult(DocumentSave.Saved);
            });

        _context.Mock<IMasterDataProvider>().Setup(provider => provider.InventoryItems).Returns(
        [
            new InventoryItemMasterInfo(1100001, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(1100004, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(UnnamedItemId, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(AwakeningOrbId, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(HarvestTicketId, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(HealthSerumId, 99999, ReleaseWindow.Never),
            new InventoryItemMasterInfo(SmallTomeId, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(SmallSpFillerId, 99999, ReleaseWindow.Always),
            new InventoryItemMasterInfo(LargeSpFillerId, 99999, ReleaseWindow.Always),
        ]);

        _client = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "Admin set account inventory item should list the items by category, including zero and unreleased balances")]
    public async Task Test1()
    {
        When("I open the player's account");
        var response = await GetAsync();

        Then("I expect each inventory item with its category, stack limit, and release status");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var account = await response.ReadContentAsAsync<TestAccountBalanceSummary>();
        account.Should().NotBeNull();
        account!.InventoryItems.Should().BeEquivalentTo(
        [
            new TestInventoryItemSummary
            {
                MasterItemId = SmallTomeId,
                Name = "Experience Tome (S)",
                Category = "Experience Tomes",
                Quantity = 40,
                MaxLimit = 99999,
                IsOpen = true,
            },
            new TestInventoryItemSummary
            {
                MasterItemId = SmallSpFillerId,
                Name = "SP Filler (S)",
                Category = "AP and SP Fillers",
                Quantity = 0,
                MaxLimit = 99999,
                IsOpen = true,
            },
            new TestInventoryItemSummary
            {
                MasterItemId = LargeSpFillerId,
                Name = "SP Filler (L)",
                Category = "AP and SP Fillers",
                Quantity = 0,
                MaxLimit = 99999,
                IsOpen = true,
            },
            new TestInventoryItemSummary
            {
                MasterItemId = HealthSerumId,
                Name = "Health Serum",
                Category = "Serums",
                Quantity = 0,
                MaxLimit = 99999,
                IsOpen = false,
            },
            new TestInventoryItemSummary
            {
                MasterItemId = AwakeningOrbId,
                Name = "Awakening Orb",
                Category = "Awakening Orbs",
                Quantity = 0,
                MaxLimit = 99999,
                IsOpen = true,
            },
            new TestInventoryItemSummary
            {
                MasterItemId = 1100004,
                Name = "Curious Cookie",
                Category = "Boost items",
                Quantity = 0,
                MaxLimit = 99999,
                IsOpen = true,
            },
            new TestInventoryItemSummary
            {
                MasterItemId = 1100001,
                Name = "Ample Incense",
                Category = "Boost items",
                Quantity = 0,
                MaxLimit = 99999,
                IsOpen = true,
            },
            new TestInventoryItemSummary
            {
                MasterItemId = HarvestTicketId,
                Name = "4★ Ally-Echo Harvest Ticket",
                Category = "Harvest tickets",
                Quantity = 0,
                MaxLimit = 99999,
                IsOpen = true,
            },
            new TestInventoryItemSummary
            {
                MasterItemId = UnnamedItemId,
                Name = "Item 1000",
                Category = "Other items",
                Quantity = 0,
                MaxLimit = 99999,
                IsOpen = true,
            },
        ], options => options.WithStrictOrdering());
    }

    [Fact(DisplayName = "Admin set account inventory item should change one item without changing other balances")]
    public async Task Test2()
    {
        Given("the player owns another inventory item");
        _player = _player with { Items = [.. _player.Items, new BalanceDataModel { MasterId = AwakeningOrbId, Quantity = 2 }] };

        When("I set small Experience Tomes to 9999");
        var response = await SetAsync(SmallTomeId, new TestAccountBalanceChange { ExpectedAmount = 40, Amount = 9999 });

        Then("I expect only the selected item's quantity to change");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = SmallTomeId, Quantity = 9999 });
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = AwakeningOrbId, Quantity = 2 });
        _player.Points.Single().Quantity.Should().Be(250);
        _player.Gems.Should().Be(50);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "Admin set account inventory item should assign an item with a zero starting balance")]
    public async Task Test3()
    {
        When("I set an unowned serum to 9999");
        var response = await SetAsync(HealthSerumId, new TestAccountBalanceChange { ExpectedAmount = 0, Amount = 9999 });

        Then("I expect the serum item to be added without changing the tome");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = HealthSerumId, Quantity = 9999 });
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = SmallTomeId, Quantity = 40 });
    }

    [Fact(DisplayName = "Admin set account inventory item should reject a stale balance")]
    public async Task Test4()
    {
        When("I submit a quantity based on an old displayed balance");
        var response = await SetAsync(SmallTomeId, new TestAccountBalanceChange { ExpectedAmount = 39, Amount = 9999 });

        Then("I expect a conflict without saving");
        response.ShouldHaveStatusCode(HttpStatusCode.Conflict);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Admin set account inventory item should reject a quantity when ")]
    [InlineData("it is negative", -1)]
    [InlineData("it exceeds the stack limit", 100000)]
    public async Task Test5(string _, int amount)
    {
        When("I submit an invalid quantity");
        var response = await SetAsync(SmallTomeId, new TestAccountBalanceChange { ExpectedAmount = 40, Amount = amount });

        Then("I expect a bad request without saving");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "InventoryItemBalanceInvalid", "The item balance must be a whole number within this item's stack limit.");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account inventory item should reject an item outside the curated catalog")]
    public async Task Test6()
    {
        When("I submit an unrelated inventory item");
        var response = await SetAsync(123456789, new TestAccountBalanceChange { ExpectedAmount = 0, Amount = 9999 });

        Then("I expect not found without saving");
        response.ShouldHaveStatusCode(HttpStatusCode.NotFound);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account inventory item should require the admin key")]
    public async Task Test7()
    {
        When("I submit an edit without an admin key");
        var response = await SetAsync(SmallTomeId, new TestAccountBalanceChange { ExpectedAmount = 40, Amount = 9999 }, key: null);

        Then("I expect unauthorized without reading the player");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
        _databaseMock.Verify(database => database.GetPlayerByNumberAsync(It.IsAny<long>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account inventory item should reject a concurrent player change")]
    public async Task Test8()
    {
        Given("another request changes the tome balance during the save");
        _databaseMock.Setup(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Returns((PlayerDataModel _) =>
            {
                _player = _player with { Version = 1, Items = [new BalanceDataModel { MasterId = SmallTomeId, Quantity = 41 }] };
                return Task.FromResult(DocumentSave.Conflict);
            });

        When("I set the old tome balance to 9999");
        var response = await SetAsync(SmallTomeId, new TestAccountBalanceChange { ExpectedAmount = 40, Amount = 9999 });

        Then("I expect a conflict and the concurrent balance retained");
        response.ShouldHaveStatusCode(HttpStatusCode.Conflict);
        _player.Items.Single().Quantity.Should().Be(41);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "Admin set account inventory item should add an SP Filler without changing another filler")]
    public async Task Test9()
    {
        Given("the player owns four small SP Fillers and no large ones");
        _player = _player with { Items = [.. _player.Items, new BalanceDataModel { MasterId = SmallSpFillerId, Quantity = 4 }] };

        When("I set large SP Fillers to 9,999");
        var response = await SetAsync(LargeSpFillerId, new TestAccountBalanceChange { ExpectedAmount = 0, Amount = 9999 });

        Then("I expect the large filler to be added and the small filler retained");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = LargeSpFillerId, Quantity = 9999 });
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = SmallSpFillerId, Quantity = 4 });
    }

    [Theory(DisplayName = "Admin set account inventory item should preserve both SP Filler balances when saving ")]
    [InlineData("Curious Cookie", 1100004)]
    [InlineData("Ample Incense", 1100001)]
    public async Task Test10(string _, long boostId)
    {
        Given("the player owns both sizes of SP Filler");
        _player = _player with
        {
            Items =
            [
                new BalanceDataModel { MasterId = SmallSpFillerId, Quantity = 4 },
                new BalanceDataModel { MasterId = LargeSpFillerId, Quantity = 7 },
            ],
        };

        When("I set the boost balance");
        var response = await SetAsync(boostId, new TestAccountBalanceChange { ExpectedAmount = 0, Amount = 25 });

        Then("I expect only the boost to be added");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = boostId, Quantity = 25 });
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = SmallSpFillerId, Quantity = 4 });
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = LargeSpFillerId, Quantity = 7 });
    }

    private async Task<HttpResponseMessage> GetAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/admin/accounts/1000001");
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private async Task<HttpResponseMessage> SetAsync(long itemId, TestAccountBalanceChange change, string? key = Defaults.AdminKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/admin/accounts/1000001/inventory-items/{itemId}")
        {
            Content = JsonContent.Create(change),
        };
        if (key is not null)
        {
            request.Headers.Add(AdminHeaders.ApiKey, key);
        }

        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
