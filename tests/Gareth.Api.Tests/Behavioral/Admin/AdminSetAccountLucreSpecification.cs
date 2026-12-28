using System.Net;
using System.Net.Http.Json;
using System.Text;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminSetAccountLucreSpecification : IDisposable
{
    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;
    private readonly HttpClient _client;
    private PlayerDataModel? _player = new()
    {
        Number = 1,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Points = [new BalanceDataModel { MasterId = 401010001, Quantity = 200 }],
        Gems = 50,
    };

    public AdminSetAccountLucreSpecification()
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

    [Fact(DisplayName = "Admin set account lucre should save an absolute amount without changing gems or other points")]
    public async Task Test1()
    {
        Given("an account with Lucre, gems and another point type");
        _player = _player! with { Points = [.. _player.Points, new BalanceDataModel { MasterId = 401020001, Quantity = 7 }] };

        When("I set the Lucre balance to 350");
        var response = await SetAsync(1000001, new TestAccountBalanceChange { ExpectedAmount = 200, Amount = 350 });

        Then("I expect the saved balances and the other point unchanged");
        await response.ShouldBeOkWithResponseAsync(new TestAccountBalanceSummary
        {
            UserId = 1000001,
            Name = null,
            Lucre = 350,
            FreeCrystals = 50,
            SpellShards = 0,
            LoginDays = 0,
            EventPoints = [],
            PlayerVersion = 0,
            TraderPoints = [],
            InventoryItems = [],
        });
        _player!.Points.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = 401020001, Quantity = 7 });
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "Admin set account lucre should reject a stale displayed balance without saving")]
    public async Task Test2()
    {
        Given("the player gained Lucre after the dashboard loaded");
        _player = _player! with { Points = [new BalanceDataModel { MasterId = 401010001, Quantity = 210 }] };

        When("I try to set Lucre based on the old value");
        var response = await SetAsync(1000001, new TestAccountBalanceChange { ExpectedAmount = 200, Amount = 350 });

        Then("I expect a conflict and no save");
        response.ShouldHaveStatusCode(HttpStatusCode.Conflict);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Admin set account lucre should reject a balance that is ")]
    [InlineData("negative", -1)]
    [InlineData("above the limit", 1_000_000_000)]
    public async Task Test3(string _, int amount)
    {
        When("I submit an out-of-range balance");
        var response = await SetAsync(1000001, new TestAccountBalanceChange { ExpectedAmount = 200, Amount = amount });

        Then("I expect a bad request and no save");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AccountBalanceInvalid", "An account balance must be a whole number from zero to 999,999,999.");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account lucre should accept an unchanged balance without writing the player")]
    public async Task Test4()
    {
        When("I save the current value");
        var response = await SetAsync(1000001, new TestAccountBalanceChange { ExpectedAmount = 200, Amount = 200 });

        Then("I expect the balances and no database write");
        await response.ShouldBeOkWithResponseAsync(new TestAccountBalanceSummary
        {
            UserId = 1000001,
            Name = null,
            Lucre = 200,
            FreeCrystals = 50,
            SpellShards = 0,
            LoginDays = 0,
            EventPoints = [],
            PlayerVersion = 0,
            TraderPoints = [],
            InventoryItems = [],
        });
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account lucre should return not found when the player has not enrolled")]
    public async Task Test5()
    {
        Given("there is no player record");
        _player = null;

        When("I submit a balance");
        var response = await SetAsync(1000001, new TestAccountBalanceChange { ExpectedAmount = 0, Amount = 20 });

        Then("I expect not found and no write");
        response.ShouldHaveStatusCode(HttpStatusCode.NotFound);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account lucre should require the admin key before changing a player")]
    public async Task Test6()
    {
        When("I save Lucre without an admin key");
        var response = await SetAsync(1000001, new TestAccountBalanceChange { ExpectedAmount = 200, Amount = 350 }, key: null);

        Then("I expect unauthorized and no player read or save");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
        _databaseMock.Verify(database => database.GetPlayerByNumberAsync(It.IsAny<long>()), Times.Never());
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account lucre should reject a stale value after a concurrent player save")]
    public async Task Test7()
    {
        Given("another request gains Lucre while the first save is in progress");
        _databaseMock.Setup(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Returns((PlayerDataModel _) =>
            {
                _player = _player! with { Version = 1, Points = [new BalanceDataModel { MasterId = 401010001, Quantity = 210 }] };
                return Task.FromResult(DocumentSave.Conflict);
            });

        When("I save Lucre based on the old value");
        var response = await SetAsync(1000001, new TestAccountBalanceChange { ExpectedAmount = 200, Amount = 350 });

        Then("I expect a conflict and no second save attempt");
        response.ShouldHaveStatusCode(HttpStatusCode.Conflict);
        _player!.Points.Single().Quantity.Should().Be(210);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "Admin set account lucre should reject an invalid expected balance")]
    public async Task Test8()
    {
        When("I submit a negative expected balance");
        var response = await SetAsync(1000001, new TestAccountBalanceChange { ExpectedAmount = -1, Amount = 350 });

        Then("I expect a named bad request and no player save");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "AccountBalanceInvalid", "An account balance must be a whole number from zero to 999,999,999.");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Admin set account lucre should refuse a body, and keep the balance, when it leaves out ")]
    [InlineData("the new amount", """{"expectedAmount":200}""")]
    [InlineData("the expected amount", """{"amount":350}""")]
    [InlineData("both amounts", "{}")]
    public async Task Test9(string _, string body)
    {
        When("I send that body");
        var response = await SendAsync(1000001, new StringContent(body, Encoding.UTF8, "application/json"), Defaults.AdminKey);

        Then("I expect a bad request whose problem says the body could not be read, and no save");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "https://tools.ietf.org/html/rfc9110#section-15.5.1", "The request body could not be read.");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    private Task<HttpResponseMessage> SetAsync(long userId, TestAccountBalanceChange change, string? key = Defaults.AdminKey) =>
        SendAsync(userId, JsonContent.Create(change), key);

    private async Task<HttpResponseMessage> SendAsync(long userId, HttpContent content, string? key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/admin/accounts/{userId}/lucre") { Content = content };
        if (key is not null)
        {
            request.Headers.Add(AdminHeaders.ApiKey, key);
        }

        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
