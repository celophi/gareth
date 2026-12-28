using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminOpenHarvestSpecification : IDisposable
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

    public AdminOpenHarvestSpecification()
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

    [Fact(DisplayName = "Admin open harvest should open a harvest by showing the game a date in its first week")]
    public async Task Test1()
    {
        When("I open the release celebration harvest");
        var response = await SendAsync(HttpMethod.Put, "/admin/calendar/harvest", new TestHarvestOpening { MasterLotteryShopId = ReleaseShopId });

        Then("I expect the Sunday after it opened, and the harvest open");
        var status = await response.ReadContentAsAsync<TestGameCalendarStatus>();
        status.GameDate.Should().Be(new DateOnly(2022, 4, 3));
        status.Harvests.Single(scheduled => scheduled.MasterLotteryShopId == ReleaseShopId).IsOpen.Should().BeTrue();
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.Is<CalendarDataModel>(saved => saved.ShiftWeeks == 245 && !saved.IsReplaying)), Times.Once());
    }

    [Fact(DisplayName = "Admin open harvest should keep the replay on, from the harvest's date")]
    public async Task Test2()
    {
        Given("a server replaying the original year");
        await SendAsync(HttpMethod.Put, "/admin/calendar/replay");

        When("I open the release celebration harvest");
        var response = await SendAsync(HttpMethod.Put, "/admin/calendar/harvest", new TestHarvestOpening { MasterLotteryShopId = ReleaseShopId });

        Then("I expect the harvest's date, still replaying, and starting over a week and more later");
        var status = await response.ReadContentAsAsync<TestGameCalendarStatus>();
        status.GameDate.Should().Be(new DateOnly(2022, 4, 3));
        status.StartsOverAt.Should().Be(new DateTimeOffset(2028, 1, 24, 6, 0, 0, TimeSpan.Zero));
    }

    [Theory(DisplayName = "Admin open harvest should refuse to open ")]
    [InlineData("a shop that is not a harvest with dates", 123, "HarvestNotFound", "This harvest does not exist.", "Shop 123 is not a harvest with dates.")]
    [InlineData("a harvest no whole week back reaches today", ShortShopId, "HarvestCannotOpen",
        "No whole number of weeks back opens this harvest today. It lasts less than a week, and today's weekday is not in it.", null)]
    public async Task Test3(string _, long shopId, string expectedType, string expectedTitle, string? expectedDetail)
    {
        When("I open it");
        var response = await SendAsync(HttpMethod.Put, "/admin/calendar/harvest", new TestHarvestOpening { MasterLotteryShopId = shopId });

        Then("I expect it refused, and nothing kept");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedType, expectedTitle, expectedDetail);
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.IsAny<CalendarDataModel>()), Times.Never());
    }
}
