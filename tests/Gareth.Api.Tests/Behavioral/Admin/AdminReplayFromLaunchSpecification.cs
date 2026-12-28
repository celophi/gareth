using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminReplayFromLaunchSpecification : IDisposable
{
    private const long ReleaseShopId = 6001002001;
    private const long ShortShopId = 6001020172;

    private static readonly HarvestScheduleMasterInfo ReleaseHarvest = new(
        ReleaseShopId, "Apr 2022 Release Celebration Harvest", "release.lottery_202204_release",
        new DateTimeOffset(2022, 4, 1, 6, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 5, 31, 5, 59, 59, TimeSpan.Zero));

    private static readonly HarvestScheduleMasterInfo ShortHarvest = new(
        ShortShopId, null, "release.lottery_202208_shadowknight_start_pu_1",
        new DateTimeOffset(2022, 8, 10, 6, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 8, 12, 5, 59, 59, TimeSpan.Zero));

    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;
    private readonly HttpClient _httpClient;

    public AdminReplayFromLaunchSpecification()
    {
        _databaseMock = _context.MockSignedRequests().Database;
        _context.Mock<IMasterDataProvider>().Setup(a => a.EventSchedule()).Returns([]);
        _context.Mock<IMasterDataProvider>().Setup(a => a.HarvestSchedule()).Returns([ReleaseHarvest, ShortHarvest]);

        _httpClient = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body, body.GetType()) };
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        return await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Admin replay from launch should show the game its first week, replaying, and say when it starts over")]
    public async Task Test1()
    {
        When("I start the replay on Sunday 13 December 2026");
        var response = await SendAsync(HttpMethod.Put, "/admin/calendar/replay");

        Then("I expect Sunday 1 May 2022, the release harvest open, and the date it starts over");
        var status = await response.ReadContentAsAsync<TestGameCalendarStatus>();
        status.GameDate.Should().Be(new DateOnly(2022, 5, 1));
        status.StartsOverAt.Should().Be(new DateTimeOffset(2027, 12, 27, 6, 0, 0, TimeSpan.Zero));
        status.Harvests.Should().Equal(
            new TestScheduledHarvestSummary
            {
                MasterLotteryShopId = ReleaseShopId,
                Name = "Release Celebration Harvest",
                OpenAt = ReleaseHarvest.OpenAt,
                CloseAt = ReleaseHarvest.CloseAt,
                IsOpen = true,
                CanOpen = true,
            },
            new TestScheduledHarvestSummary
            {
                MasterLotteryShopId = ShortShopId,
                Name = "Harvest 6001020172",
                OpenAt = ShortHarvest.OpenAt,
                CloseAt = ShortHarvest.CloseAt,
                IsOpen = false,
                CanOpen = false,
            });

        Then("I expect it kept as a replay");
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.Is<CalendarDataModel>(saved => saved.ShiftWeeks == 241 && saved.IsReplaying)), Times.Once());
    }

    [Fact(DisplayName = "Admin replay from launch should be turned off by going back to today")]
    public async Task Test2()
    {
        Given("a server replaying the original year");
        await SendAsync(HttpMethod.Put, "/admin/calendar/replay");

        When("I set the game date to today");
        var response = await SendAsync(HttpMethod.Put, "/admin/calendar", new TestGameDateChange { GameDate = "today" });

        Then("I expect today, and nothing to start over");
        var status = await response.ReadContentAsAsync<TestGameCalendarStatus>();
        status.WeeksBack.Should().Be(0);
        status.StartsOverAt.Should().BeNull();
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.Is<CalendarDataModel>(saved => saved.ShiftWeeks == 0 && !saved.IsReplaying)), Times.Once());
    }
}
