using System.Net.Http.Json;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminOpenEventSpecification : IDisposable
{
    private const long StoryEpisodeId = 400001;
    private const long ShortEpisodeId = 400002;
    private const long FutureEpisodeId = 400003;

    private static readonly EventScheduleMasterInfo StoryEvent = new(
        StoryEpisodeId, "release.event_scenario_1",
        new DateTimeOffset(2022, 4, 29, 6, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 5, 31, 5, 59, 59, TimeSpan.Zero));

    private static readonly EventScheduleMasterInfo ShortEvent = new(
        ShortEpisodeId, "release.campaign_202207_download_300_present_1",
        new DateTimeOffset(2022, 7, 15, 6, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 7, 16, 5, 59, 59, TimeSpan.Zero));

    private static readonly EventScheduleMasterInfo FutureEvent = new(
        FutureEpisodeId, "release.event_ranking_202701_1", new DateTimeOffset(2027, 1, 20, 6, 0, 0, TimeSpan.Zero), null);

    private readonly BehavioralTestContext<Program> _context = new(WebApplicationFactoryFixture.CommandLineArguments());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;
    private readonly HttpClient _httpClient;

    public AdminOpenEventSpecification()
    {
        _databaseMock = _context.MockSignedRequests().Database;
        _context.Mock<IMasterDataProvider>().Setup(a => a.EventSchedule()).Returns([StoryEvent, ShortEvent, FutureEvent]);
        _httpClient = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body, body.GetType()) };
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        return await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Admin open event should open an event by showing the game a date in its first week")]
    public async Task Test1()
    {
        When("I open the story event");
        var response = await SendAsync(HttpMethod.Put, "/admin/calendar/event", new TestEventOpening { MasterQuestEpisodeId = StoryEpisodeId });

        Then("I expect the Sunday after it opened, and the event open");
        var status = await response.ReadContentAsAsync<TestGameCalendarStatus>();
        status.GameDate.Should().Be(new DateOnly(2022, 5, 1));
        status.Events.Single(scheduled => scheduled.MasterQuestEpisodeId == StoryEpisodeId).IsOpen.Should().BeTrue();
    }

    [Theory(DisplayName = "Admin open event should refuse to open ")]
    [InlineData("an episode that is not an event with dates", 123, "EventNotFound", "This event does not exist.", "Episode 123 is not an event with dates.")]
    [InlineData("an event no whole week back reaches today", ShortEpisodeId, "EventCannotOpen",
        "No whole number of weeks back opens this event today. It has not started yet, or it lasts less than a week and today's weekday is not in it.", null)]
    public async Task Test2(string _, long episodeId, string expectedType, string expectedTitle, string? expectedDetail)
    {
        When("I open it");
        var response = await SendAsync(HttpMethod.Put, "/admin/calendar/event", new TestEventOpening { MasterQuestEpisodeId = episodeId });

        Then("I expect it refused, and nothing kept");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedType, expectedTitle, expectedDetail);
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.IsAny<CalendarDataModel>()), Times.Never());
    }
}
