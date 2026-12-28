using System.Net.Http.Json;
using Gareth.Domain.Providers.MasterData;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminCalendarSpecification : IDisposable
{
    private const long StoryEpisodeId = 400001;
    private const long ShortEpisodeId = 400002;
    private const long FutureEpisodeId = 400003;
    private const long ReleaseHarvestShopId = 500001;

    private static readonly EventScheduleMasterInfo StoryEvent = new(
        StoryEpisodeId, "release.event_scenario_1",
        new DateTimeOffset(2022, 4, 29, 6, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 5, 31, 5, 59, 59, TimeSpan.Zero));

    private static readonly EventScheduleMasterInfo ShortEvent = new(
        ShortEpisodeId, "release.campaign_202207_download_300_present_1",
        new DateTimeOffset(2022, 7, 15, 6, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 7, 16, 5, 59, 59, TimeSpan.Zero));

    private static readonly EventScheduleMasterInfo FutureEvent = new(
        FutureEpisodeId, "release.event_ranking_202701_1", new DateTimeOffset(2027, 1, 20, 6, 0, 0, TimeSpan.Zero), null);

    private static readonly HarvestScheduleMasterInfo ReleaseHarvest = new(
        ReleaseHarvestShopId, "Apr 2022 Release Celebration Harvest", "release.lottery_202204_1",
        new DateTimeOffset(2022, 4, 27, 6, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 5, 31, 5, 59, 59, TimeSpan.Zero));

    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly HttpClient _httpClient;

    public AdminCalendarSpecification()
    {
        _context.MockSignedRequests();
        var masterData = _context.Mock<IMasterDataProvider>();
        masterData.Setup(a => a.EventSchedule()).Returns([StoryEvent, ShortEvent, FutureEvent]);
        masterData.Setup(a => a.HarvestSchedule()).Returns([ReleaseHarvest]);
        _httpClient = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body, body.GetType()) };
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        return await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Admin calendar should show today's date, and every event and harvest with whether it is open and can be opened")]
    public async Task Test1()
    {
        When("I get the calendar");
        var response = await SendAsync(HttpMethod.Get, "/admin/calendar");

        Then("I expect today, no event open, and only the story event and the harvest able to open");
        await response.ShouldBeOkWithResponseAsync(new GameCalendarStatus(0, new DateOnly(2026, 12, 13),
        [
            new(StoryEpisodeId, "Story event 1", StoryEvent.ReleaseLabel, StoryEvent.OpenAt, StoryEvent.CloseAt, false, true),
            new(ShortEpisodeId, "Campaign gift quest, July 2022 (part 1)", ShortEvent.ReleaseLabel, ShortEvent.OpenAt, ShortEvent.CloseAt, false, false),
            new(FutureEpisodeId, "Ranked event, January 2027", FutureEvent.ReleaseLabel, FutureEvent.OpenAt, null, false, false),
        ])
        {
            Harvests = [new(ReleaseHarvestShopId, "Release Celebration Harvest", ReleaseHarvest.OpenAt, ReleaseHarvest.CloseAt, false, true)],
        });
    }
}
