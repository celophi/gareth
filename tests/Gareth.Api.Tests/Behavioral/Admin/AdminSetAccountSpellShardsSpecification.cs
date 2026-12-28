using System.Net;
using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Inventories;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminSetAccountSpellShardsSpecification : IDisposable
{
    private const long OtherPointId = 401020004;
    private const long OtherItemId = 1050001;

    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;
    private readonly HttpClient _client;
    private PlayerDataModel _player = new()
    {
        Number = 1,
        Name = "Quilta",
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Points =
        [
            new BalanceDataModel { MasterId = Balances.LucrePointId, Quantity = 500 },
            new BalanceDataModel { MasterId = Balances.SpellShardPointId, Quantity = 35 },
            new BalanceDataModel { MasterId = OtherPointId, Quantity = 47 },
        ],
        Items = [new BalanceDataModel { MasterId = OtherItemId, Quantity = 3 }],
        Gems = 80,
    };

    public AdminSetAccountSpellShardsSpecification()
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

    [Fact(DisplayName = "Admin set account spell shards should show the player's point balance")]
    public async Task Test1()
    {
        When("I open an account with Spell Shards");
        var response = await GetAsync();

        Then("I expect the point balance in the account summary");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var account = await response.ReadContentAsAsync<TestAccountBalanceSummary>();
        account.Should().NotBeNull();
        account!.SpellShards.Should().Be(35);
        account.Lucre.Should().Be(500);
    }

    [Fact(DisplayName = "Admin set account spell shards should change only the shard point balance")]
    public async Task Test2()
    {
        When("I set Spell Shards to 9999");
        var response = await SetAsync(new TestAccountBalanceChange { ExpectedAmount = 35, Amount = 9999 });

        Then("I expect the shard points to change without changing other points, items or crystals");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        _player.Points.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = Balances.SpellShardPointId, Quantity = 9999 });
        _player.Points.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = Balances.LucrePointId, Quantity = 500 });
        _player.Points.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = OtherPointId, Quantity = 47 });
        _player.Items.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = OtherItemId, Quantity = 3 });
        _player.Gems.Should().Be(80);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "Admin set account spell shards should create a missing point balance")]
    public async Task Test3()
    {
        Given("an account that has not earned any Spell Shards");
        _player = _player with { Points = [.. _player.Points.Where(point => point.MasterId != Balances.SpellShardPointId)] };

        When("I set its shard balance from zero to 9999");
        var response = await SetAsync(new TestAccountBalanceChange { ExpectedAmount = 0, Amount = 9999 });

        Then("I expect a new point balance in the account summary");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var account = await response.ReadContentAsAsync<TestAccountBalanceSummary>();
        account!.SpellShards.Should().Be(9999);
        _player.Points.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = Balances.SpellShardPointId, Quantity = 9999 });
    }

    [Fact(DisplayName = "Admin set account spell shards should reject a stale balance")]
    public async Task Test4()
    {
        When("I submit an edit based on an outdated shard balance");
        var response = await SetAsync(new TestAccountBalanceChange { ExpectedAmount = 34, Amount = 9999 });

        Then("I expect a conflict without saving");
        response.ShouldHaveStatusCode(HttpStatusCode.Conflict);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Admin set account spell shards should reject an amount when ")]
    [InlineData("it is negative", -1)]
    [InlineData("it exceeds the point limit", 1_000_000_000)]
    public async Task Test5(string _, int amount)
    {
        When("I submit an invalid shard amount");
        var response = await SetAsync(new TestAccountBalanceChange { ExpectedAmount = 35, Amount = amount });

        Then("I expect a bad request without saving");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AccountBalanceInvalid", "An account balance must be a whole number from zero to 999,999,999.");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account spell shards should accept an unchanged amount without saving")]
    public async Task Test6()
    {
        When("I submit the current shard amount");
        var response = await SetAsync(new TestAccountBalanceChange { ExpectedAmount = 35, Amount = 35 });

        Then("I expect the same balance without a database write");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account spell shards should require the admin key")]
    public async Task Test7()
    {
        When("I submit a shard edit without the admin key");
        var response = await SetAsync(new TestAccountBalanceChange { ExpectedAmount = 35, Amount = 9999 }, key: null);

        Then("I expect an unauthorized response without reading the player");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
        _databaseMock.Verify(database => database.GetPlayerByNumberAsync(It.IsAny<long>()), Times.Never());
    }

    private async Task<HttpResponseMessage> GetAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/admin/accounts/1000001");
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private async Task<HttpResponseMessage> SetAsync(TestAccountBalanceChange change, string? key = Defaults.AdminKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/admin/accounts/1000001/spell-shards")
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
