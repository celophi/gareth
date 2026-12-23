using System.Net.Http.Json;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Shared;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class CalendarSpecification : IDisposable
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

    public CalendarSpecification()
    {
        _databaseMock = _context.MockSignedRequests().Database;
        _context.Mock<IMasterDataProvider>().Setup(a => a.EventSchedule()).Returns([StoryEvent, ShortEvent, FutureEvent]);
        _httpClient = _context.CreateClient();
    }

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "Admin calendar should show today's date, and every event with whether it is open and can be opened")]
    public async Task Test1()
    {
        When("I get the calendar");
        var response = await SendAsync(HttpMethod.Get, "/admin/calendar");

        Then("I expect today, no event open, and only the story event able to open");
        await response.ShouldBeOkWithResponseAsync(new GameCalendarStatus(0, new DateOnly(2026, 12, 13),
        [
            new(StoryEpisodeId, "Story event 1", StoryEvent.ReleaseLabel, StoryEvent.OpenAt, StoryEvent.CloseAt, false, true),
            new(ShortEpisodeId, "Campaign gift quest, July 2022 (part 1)", ShortEvent.ReleaseLabel, ShortEvent.OpenAt, ShortEvent.CloseAt, false, false),
            new(FutureEpisodeId, "Ranked event, January 2027", FutureEvent.ReleaseLabel, FutureEvent.OpenAt, null, false, false),
        ]));
    }

    [Fact(DisplayName = "Admin calendar should show the game a date the nearest whole week back, and keep it with the date before")]
    public async Task Test2()
    {
        When("I set the game date to Sunday 12 June 2022");
        var response = await SendAsync(HttpMethod.Put, "/admin/calendar", new GameDateChange("2022-06-12"));

        Then("I expect 235 weeks back, kept with today as the date before");
        var status = await response.ReadContentAsAsync<GameCalendarStatus>();
        status.WeeksBack.Should().Be(235);
        status.GameDate.Should().Be(new DateOnly(2022, 6, 12));
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.Is<CalendarDataModel>(saved => saved.ShiftWeeks == 235 && saved.EarlierShiftWeeks.SequenceEqual(new[] { 0 }))), Times.Once());
    }

    [Fact(DisplayName = "Admin calendar should go back to today's date")]
    public async Task Test3()
    {
        Given("the game date set to 2022");
        await SendAsync(HttpMethod.Put, "/admin/calendar", new GameDateChange("2022-06-12"));

        When("I set the game date to today");
        var response = await SendAsync(HttpMethod.Put, "/admin/calendar", new GameDateChange("Today"));

        Then("I expect no weeks back, kept with 2022 as the date before");
        (await response.ReadContentAsAsync<GameCalendarStatus>()).WeeksBack.Should().Be(0);
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.Is<CalendarDataModel>(saved => saved.ShiftWeeks == 0 && saved.EarlierShiftWeeks.SequenceEqual(new[] { 235 }))), Times.Once());
    }

    [Theory(DisplayName = "Admin calendar should refuse a game date ")]
    [InlineData("that is not a date", "12/06/2022", "Give the game date as yyyy-MM-dd or today.")]
    [InlineData("that is missing", null, "Give the game date as yyyy-MM-dd or today.")]
    [InlineData("in the future", "2027-01-01", "2027-01-01 is not a date the game can show.")]
    [InlineData("over a hundred years ago", "1900-01-01", "1900-01-01 is not a date the game can show.")]
    public async Task Test4(string _, string? gameDate, string expectedDetail)
    {
        When("I set the game date");
        var response = await SendAsync(HttpMethod.Put, "/admin/calendar", new GameDateChange(gameDate));

        Then("I expect it refused, and nothing kept");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "GameDateOutOfRange", "The game date must be a date in the last hundred years, and not in the future.", expectedDetail);
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.IsAny<CalendarDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Admin calendar should open an event by showing the game a date in its first week")]
    public async Task Test5()
    {
        When("I open the story event");
        var response = await SendAsync(HttpMethod.Put, "/admin/calendar/event", new EventOpening(StoryEpisodeId));

        Then("I expect the Sunday after it opened, and the event open");
        var status = await response.ReadContentAsAsync<GameCalendarStatus>();
        status.GameDate.Should().Be(new DateOnly(2022, 5, 1));
        status.Events.Single(scheduled => scheduled.MasterQuestEpisodeId == StoryEpisodeId).IsOpen.Should().BeTrue();
    }

    [Theory(DisplayName = "Admin calendar should refuse to open ")]
    [InlineData("an episode that is not an event with dates", 123, "EventNotFound", "This event does not exist.", "Episode 123 is not an event with dates.")]
    [InlineData("an event no whole week back reaches today", ShortEpisodeId, "EventCannotOpen",
        "No whole number of weeks back opens this event today. It has not started yet, or it lasts less than a week and today's weekday is not in it.", null)]
    public async Task Test6(string _, long episodeId, string expectedType, string expectedTitle, string? expectedDetail)
    {
        When("I open it");
        var response = await SendAsync(HttpMethod.Put, "/admin/calendar/event", new EventOpening(episodeId));

        Then("I expect it refused, and nothing kept");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedType, expectedTitle, expectedDetail);
        _databaseMock.Verify(a => a.SaveCalendarAsync(It.IsAny<CalendarDataModel>()), Times.Never());
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body, body.GetType()) };
        request.Headers.Add(AdminHeaders.ApiKey, Defaults.AdminKey);
        return await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
