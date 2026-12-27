using System.Net;
using System.Net.Http.Json;
using Gareth.Domain.Inventories;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminSetAccountAllyEchoHarvestTicketsSpecification : IDisposable
{
    private const long OtherItemId = 1010002;

    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;
    private readonly HttpClient _client;
    private PlayerDataModel _player = new()
    {
        Number = 1,
        Name = "Quilta",
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Items =
        [
            new BalanceDataModel { MasterId = Balances.AllyEchoHarvestTicketItemId, Quantity = 1 },
            new BalanceDataModel { MasterId = OtherItemId, Quantity = 4 },
        ],
        Gems = 80,
    };

    public AdminSetAccountAllyEchoHarvestTicketsSpecification()
    {
        _databaseMock = _context.Mock<IGameDatabaseProvider>();
        _databaseMock.Setup(database => database.GetPlayerByNumberAsync(1)).ReturnsAsync(() => _player);
        _databaseMock.Setup(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Returns((PlayerDataModel saved) =>
            {
                _player = saved;
                return Task.FromResult(DocumentSave.Saved);
            });

        _client = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "Admin set account ally echo harvest tickets should show the ticket balance")]
    public async Task Test1()
    {
        When("I open an account with one harvest ticket");
        var response = await GetAsync();

        Then("I expect the ticket balance in the account summary");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var account = await response.Content.ReadFromJsonAsync<AccountBalanceSummary>(TestContext.Current.CancellationToken);
        account!.AllyEchoHarvestTickets.Should().Be(1);
    }

    [Fact(DisplayName = "Admin set account ally echo harvest tickets should set only the ticket balance")]
    public async Task Test2()
    {
        When("I set the ticket balance to 999");
        var response = await SetAsync(new AccountBalanceChange(1, 999));

        Then("I expect 999 tickets without changing other items or crystals");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var account = await response.Content.ReadFromJsonAsync<AccountBalanceSummary>(TestContext.Current.CancellationToken);
        account!.AllyEchoHarvestTickets.Should().Be(999);
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = Balances.AllyEchoHarvestTicketItemId, Quantity = 999 });
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = OtherItemId, Quantity = 4 });
        _player.Gems.Should().Be(80);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "Admin set account ally echo harvest tickets should reject an outdated balance")]
    public async Task Test3()
    {
        When("I submit an edit based on an outdated ticket balance");
        var response = await SetAsync(new AccountBalanceChange(0, 999));

        Then("I expect a conflict without saving");
        response.ShouldHaveStatusCode(HttpStatusCode.Conflict);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Admin set account ally echo harvest tickets should reject an amount when ")]
    [InlineData("it is negative", -1)]
    [InlineData("it exceeds the item limit", 100_000)]
    public async Task Test4(string _, int amount)
    {
        When("I submit an invalid ticket amount");
        var response = await SetAsync(new AccountBalanceChange(1, amount));

        Then("I expect a bad request without saving");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "HarvestTicketBalanceInvalid", "The harvest ticket balance must be a whole number from zero to 99,999.");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account ally echo harvest tickets should require the admin key")]
    public async Task Test5()
    {
        When("I submit a ticket edit without the admin key");
        var response = await SetAsync(new AccountBalanceChange(1, 999), key: null);

        Then("I expect an unauthorized response without reading the player");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
        _databaseMock.Verify(database => database.GetPlayerByNumberAsync(It.IsAny<long>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account ally echo harvest tickets should create a missing ticket balance")]
    public async Task Test6()
    {
        Given("the player has not earned a harvest ticket");
        _player = _player with { Items = [.. _player.Items.Where(item => item.MasterId != Balances.AllyEchoHarvestTicketItemId)] };

        When("I set the ticket balance from zero to 999");
        var response = await SetAsync(new AccountBalanceChange(0, 999));

        Then("I expect a new ticket item without changing other inventory");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var account = await response.Content.ReadFromJsonAsync<AccountBalanceSummary>(TestContext.Current.CancellationToken);
        account!.AllyEchoHarvestTickets.Should().Be(999);
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = Balances.AllyEchoHarvestTicketItemId, Quantity = 999 });
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = OtherItemId, Quantity = 4 });
    }

    private async Task<HttpResponseMessage> GetAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/admin/accounts/1000001");
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private async Task<HttpResponseMessage> SetAsync(AccountBalanceChange change, string? key = Defaults.AdminKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/admin/accounts/1000001/ally-echo-harvest-tickets")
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
