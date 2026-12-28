using System.Net;
using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminSetAccountEventPointsSpecification : IDisposable
{
    private const long NormalEpId = 401020011;
    private const long HighLevelEpId = 401020012;
    private const long MissionPointsId = 401020004;

    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;
    private readonly HttpClient _client;
    private PlayerDataModel _player = new()
    {
        Number = 1,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Points =
        [
            new BalanceDataModel { MasterId = 401010001, Quantity = 500 },
            new BalanceDataModel { MasterId = NormalEpId, Quantity = 1548 },
            new BalanceDataModel { MasterId = MissionPointsId, Quantity = 47 },
        ],
        Gems = 80,
    };

    public AdminSetAccountEventPointsSpecification()
    {
        _databaseMock = _context.Mock<IGameDatabaseProvider>();
        _databaseMock.Setup(database => database.GetPlayerByNumberAsync(1)).ReturnsAsync(() => _player);
        _databaseMock.Setup(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Returns((PlayerDataModel saved) =>
            {
                _player = saved;
                return Task.FromResult(DocumentSave.Saved);
            });

        var masterData = _context.Mock<IMasterDataProvider>();
        masterData.Setup(provider => provider.EventPoints).Returns(
        [
            new EventPointMasterInfo(NormalEpId, [ReleaseWindow.Never, ReleaseWindow.Always]),
            new EventPointMasterInfo(HighLevelEpId, [ReleaseWindow.Never]),
        ]);

        _client = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "Admin set account event points should list normal and high level EP separately, including zero balances")]
    public async Task Test1()
    {
        When("I open an account with normal EP only");
        var response = await GetAsync();

        Then("I expect both EP balances and availability, but no mission points in the catalog");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var account = await response.ReadContentAsAsync<TestAccountBalanceSummary>();
        account.Should().NotBeNull();
        account!.EventPoints.Should().BeEquivalentTo(
        [
            new TestEventPointSummary
            {
                MasterPointId = NormalEpId,
                Name = "EP (Trail to the Toughest)",
                Quantity = 1548,
                MaxLimit = 999_999_999,
                IsOpen = true,
            },
            new TestEventPointSummary
            {
                MasterPointId = HighLevelEpId,
                Name = "High Level EP (Trail to the Toughest)",
                Quantity = 0,
                MaxLimit = 999_999_999,
                IsOpen = false,
            },
        ], options => options.WithStrictOrdering());
    }

    [Fact(DisplayName = "Admin set account event points should change only the selected EP balance")]
    public async Task Test2()
    {
        When("I set normal EP to 9999");
        var response = await SetAsync(NormalEpId, new TestAccountBalanceChange { ExpectedAmount = 1548, Amount = 9999 });

        Then("I expect normal EP to change and all other points and gems to stay the same");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        _player.Points.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = NormalEpId, Quantity = 9999 });
        _player.Points.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = MissionPointsId, Quantity = 47 });
        _player.Points.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = 401010001, Quantity = 500 });
        _player.Gems.Should().Be(80);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Fact(DisplayName = "Admin set account event points should create a zero high level EP balance")]
    public async Task Test3()
    {
        When("I set high level EP from zero to 9999");
        var response = await SetAsync(HighLevelEpId, new TestAccountBalanceChange { ExpectedAmount = 0, Amount = 9999 });

        Then("I expect only high level EP to be added");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        _player.Points.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = HighLevelEpId, Quantity = 9999 });
        _player.Points.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = NormalEpId, Quantity = 1548 });
        _player.Points.Should().ContainEquivalentOf(new BalanceDataModel { MasterId = MissionPointsId, Quantity = 47 });
    }

    [Fact(DisplayName = "Admin set account event points should reject a stale expected balance")]
    public async Task Test4()
    {
        When("I submit an edit based on an outdated EP balance");
        var response = await SetAsync(NormalEpId, new TestAccountBalanceChange { ExpectedAmount = 1547, Amount = 9999 });

        Then("I expect a conflict without saving");
        response.ShouldHaveStatusCode(HttpStatusCode.Conflict);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Admin set account event points should reject an amount when ")]
    [InlineData("it is negative", -1)]
    [InlineData("it exceeds the point limit", 1_000_000_000)]
    public async Task Test5(string _, int amount)
    {
        When("I submit an invalid EP amount");
        var response = await SetAsync(NormalEpId, new TestAccountBalanceChange { ExpectedAmount = 1548, Amount = amount });

        Then("I expect a bad request without saving");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "EventPointBalanceInvalid", "Event points must be a whole number from zero to 999,999,999.");
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Admin set account event points should reject a point ID when ")]
    [InlineData("it is mission points", MissionPointsId)]
    [InlineData("it is unknown", 9999)]
    public async Task Test6(string _, long pointId)
    {
        When("I submit the ID of a point no EP Trader takes");
        var response = await SetAsync(pointId, new TestAccountBalanceChange { ExpectedAmount = 0, Amount = 9999 });

        Then("I expect not found without saving");
        response.ShouldHaveStatusCode(HttpStatusCode.NotFound);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account event points should require the admin key")]
    public async Task Test7()
    {
        When("I submit an EP edit without the admin key");
        var response = await SetAsync(NormalEpId, new TestAccountBalanceChange { ExpectedAmount = 1548, Amount = 9999 }, key: null);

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

    private async Task<HttpResponseMessage> SetAsync(long pointId, TestAccountBalanceChange change, string? key = Defaults.AdminKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/admin/accounts/1000001/event-points/{pointId}")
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
