using System.Net;
using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminSetAccountLoginDaysSpecification : IDisposable
{
    private const long SevenId = 8001010001;
    private const long FourteenId = 8001010002;
    private const long ThirtyId = 8001010003;

    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;
    private readonly HttpClient _client;
    private PlayerDataModel _player = new()
    {
        Number = 1,
        Name = "Quilta",
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        MissionsSeenAt = Defaults.UtcNow.ToUnixTimeSeconds(),
        Missions =
        [
            new MissionDataModel { MasterMissionId = SevenId, Count = 14, Status = (int)MissionStatus.Received },
            new MissionDataModel { MasterMissionId = FourteenId, Count = 14, Status = (int)MissionStatus.Received },
            new MissionDataModel { MasterMissionId = ThirtyId, Count = 14, Status = (int)MissionStatus.Progress },
        ],
    };

    public AdminSetAccountLoginDaysSpecification()
    {
        _databaseMock = _context.Mock<IGameDatabaseProvider>();
        _databaseMock.Setup(database => database.GetPlayerByNumberAsync(1)).ReturnsAsync(() => _player);
        _databaseMock.Setup(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Returns((PlayerDataModel saved) =>
            {
                _player = saved;
                return Task.FromResult(DocumentSave.Saved);
            });

        MissionMasterInfo[] missions =
        [
            LoginMission(SevenId, 7),
            LoginMission(FourteenId, 14, SevenId),
            LoginMission(ThirtyId, 30, FourteenId),
        ];
        var masterData = _context.Mock<IMasterDataProvider>();
        masterData.Setup(data => data.Missions).Returns(missions);
        masterData.Setup(data => data.FindMission(It.IsAny<long>()))
            .Returns((long id) => missions.FirstOrDefault(mission => mission.MasterMissionId == id));

        _client = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "Admin set account login days should show the normal mission chain count")]
    public async Task Test1()
    {
        When("I open the player's account");
        var response = await GetAsync();

        Then("I expect fourteen login days in the summary");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var account = await response.ReadContentAsAsync<TestAccountBalanceSummary>();
        account!.LoginDays.Should().Be(14);
    }

    [Fact(DisplayName = "Admin set account login days should raise days without changing claimed rewards")]
    public async Task Test2()
    {
        Given("the current login count is fourteen days");
        var seenAt = _player.MissionsSeenAt;

        When("I raise the count to thirty days");
        var response = await SetAsync(new TestAccountBalanceChange { ExpectedAmount = 14, Amount = 30 });

        Then("I expect only the active login mission to change");
        response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var account = await response.ReadContentAsAsync<TestAccountBalanceSummary>();
        account!.LoginDays.Should().Be(30);
        _player.Missions.Should().ContainEquivalentOf(new MissionDataModel { MasterMissionId = SevenId, Count = 14, Status = (int)MissionStatus.Received });
        _player.Missions.Should().ContainEquivalentOf(new MissionDataModel { MasterMissionId = FourteenId, Count = 14, Status = (int)MissionStatus.Received });
        _player.Missions.Should().ContainEquivalentOf(new MissionDataModel { MasterMissionId = ThirtyId, Count = 30, Status = (int)MissionStatus.Clear });
        _player.MissionsSeenAt.Should().Be(seenAt);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Once());
    }

    [Theory(DisplayName = "Admin set account login days should refuse an edit when ")]
    [InlineData("the displayed count is stale", 13, 30, HttpStatusCode.Conflict)]
    [InlineData("the new count goes backward", 14, 13, HttpStatusCode.BadRequest)]
    [InlineData("the count exceeds the limit", 14, 10_000, HttpStatusCode.BadRequest)]
    public async Task Test3(string _, int expected, int amount, HttpStatusCode status)
    {
        When("I submit the guarded login day edit");
        var response = await SetAsync(new TestAccountBalanceChange { ExpectedAmount = expected, Amount = amount });

        Then("I expect the request refused without saving");
        response.ShouldHaveStatusCode(status);
        _databaseMock.Verify(database => database.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin set account login days should require the admin key")]
    public async Task Test4()
    {
        When("I submit an edit without the admin key");
        var response = await SetAsync(new TestAccountBalanceChange { ExpectedAmount = 14, Amount = 30 }, key: null);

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
        using var request = new HttpRequestMessage(HttpMethod.Put, "/admin/accounts/1000001/login-days")
        {
            Content = JsonContent.Create(change),
        };
        if (key is not null)
        {
            request.Headers.Add(AdminHeaders.ApiKey, key);
        }

        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static MissionMasterInfo LoginMission(long id, int goal, long trigger = 0) =>
        new(id, MissionMasterInfo.NormalCategory, MissionTypes.LoginCount, trigger, goal, "", "", 0, 0, ReleaseWindow.Always);
}
