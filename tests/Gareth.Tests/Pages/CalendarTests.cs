using System.Net;
using Gareth.Components.Pages;
using Gareth.Services;
using Gareth.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Tests.Pages;

public class CalendarTests : BunitContext
{
    private static readonly ScheduledEventSummary StoryEvent = new(
        40000001, "Story event 1", "release.event_scenario_1",
        new DateTimeOffset(2022, 4, 29, 6, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 5, 31, 5, 59, 59, TimeSpan.Zero), false, true);

    private static readonly ScheduledEventSummary RankedEvent = new(
        40000002, "Ranked event, May 2022", "release.event_ranking_202205_1",
        new DateTimeOffset(2022, 5, 20, 6, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 5, 31, 5, 59, 59, TimeSpan.Zero), true, true);

    private static readonly ScheduledEventSummary ShortEvent = new(
        40000003, "Gift quest, July 2022 (part 1)", "release.campaign_202207_download_300_present_1",
        new DateTimeOffset(2022, 7, 15, 6, 0, 0, TimeSpan.Zero), null, false, false);

    private static readonly GameCalendarStatus Shifted = new(236, new DateOnly(2022, 5, 24), [StoryEvent, RankedEvent, ShortEvent]);

    private static readonly GameCalendarStatus Today = new(0, new DateOnly(2026, 12, 21), [StoryEvent]);

    public CalendarTests() => Services.AddSingleton(TimeProvider.System);

    [Fact(DisplayName = "Game date page should show the date the game shows and how many weeks back it is")]
    public void Test1()
    {
        Given("the server shows the game a date 236 weeks back");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Calendar = () => Task.FromResult(Shifted) });

        When("I show the game date page");
        var cut = Render<Calendar>();

        Then("I expect the date in words and the weeks back");
        var facts = cut.FindAll("dl.facts > div").Select(fact => fact.QuerySelector("dd")!.TextContent.Trim()).ToList();
        facts.Should().Equal("Tuesday 24 May 2022", "236 weeks");
    }

    [Fact(DisplayName = "Game date page should say the date is today's, and offer no way back to it, when the game shows today")]
    public void Test2()
    {
        Given("the server shows the game today's date");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Calendar = () => Task.FromResult(Today) });

        When("I show the game date page");
        var cut = Render<Calendar>();

        Then("I expect today's date to be named and no back to today button");
        cut.Markup.Should().Contain("None: today's date");
        cut.FindAll("button").Select(button => button.TextContent).Should().NotContain("Back to today");
    }

    [Fact(DisplayName = "Game date page should set the chosen date and confirm it")]
    public void Test3()
    {
        Given("the server takes any date");
        var sent = new List<string>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Calendar = () => Task.FromResult(Today),
            ChangeGameDate = date =>
            {
                sent.Add(date);
                return Task.FromResult(Shifted);
            },
        });
        var cut = Render<Calendar>();

        Given("25 May 2022 chosen");
        cut.Find("#game-date").Change("2022-05-25");

        When("I set it");
        cut.Find("form").Submit();

        Then("I expect the date sent and the new date confirmed");
        sent.Should().Equal("2022-05-25");
        cut.Find("[role=status]").TextContent.Should().Be("The game now shows 2022-05-24.");
    }

    [Fact(DisplayName = "Game date page should go back to today's date")]
    public void Test4()
    {
        Given("the server shows the game a date 236 weeks back");
        var sent = new List<string>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Calendar = () => Task.FromResult(Shifted),
            ChangeGameDate = date =>
            {
                sent.Add(date);
                return Task.FromResult(Today);
            },
        });
        var cut = Render<Calendar>();

        When("I go back to today");
        cut.FindAll("button").Single(button => button.TextContent == "Back to today").Click();

        Then("I expect today asked for and today's date confirmed");
        sent.Should().Equal(GameDateChange.Today);
        cut.Find("[role=status]").TextContent.Should().Be("The game now shows 2026-12-21.");
    }

    [Fact(DisplayName = "Game date page should open an event and say it is open")]
    public void Test5()
    {
        Given("the server can open the first story event");
        var opened = new List<long>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Calendar = () => Task.FromResult(Today),
            OpenEvent = episode =>
            {
                opened.Add(episode);
                return Task.FromResult(Shifted);
            },
        });
        var cut = Render<Calendar>();

        When("I open it");
        cut.Find("tbody tr button").Click();

        Then("I expect its episode asked for and the event named as open");
        opened.Should().Equal(StoryEvent.MasterQuestEpisodeId);
        cut.Find("[role=status]").TextContent.Should().Be("The game now shows 2022-05-24, and Story event 1 is open.");
    }

    [Fact(DisplayName = "Game date page should mark open events, and say when an event cannot be opened today")]
    public void Test6()
    {
        Given("the server shows the game a date with one event open and one that cannot open today");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Calendar = () => Task.FromResult(Shifted) });

        When("I show the game date page");
        var cut = Render<Calendar>();

        Then("I expect an open button only for the event that is closed and can open");
        var rows = cut.FindAll("tbody tr").Select(row => (Name: row.Children[0].TextContent, Now: row.Children[3].TextContent.Trim(), Action: row.Children[4].TextContent.Trim())).ToList();
        rows.Should().Equal(
            ("Story event 1", string.Empty, "Open"),
            ("Ranked event, May 2022", "Open", string.Empty),
            ("Gift quest, July 2022 (part 1)", string.Empty, "Not today"));
        cut.Find("tbody tr button").GetAttribute("aria-label").Should().Be("Open Story event 1");
        cut.FindAll("tbody tr")[2].Children[2].TextContent.Trim().Should().Be("Never");
    }

    [Fact(DisplayName = "Game date page should show the server's reason when it refuses a change")]
    public void Test7()
    {
        Given("the server refuses the date");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Calendar = () => Task.FromResult(Today),
            ChangeGameDate = _ => throw new HttpRequestException("1900-01-01 is not a date the game can show.", null, HttpStatusCode.BadRequest),
        });
        var cut = Render<Calendar>();

        Given("1 January 1900 chosen");
        cut.Find("#game-date").Change("1900-01-01");

        When("I set the date");
        cut.Find("form").Submit();

        Then("I expect the reason as an alert, and the buttons usable again");
        cut.Find("[role=alert]").TextContent.Should().Be("1900-01-01 is not a date the game can show.");
        cut.FindAll("button").Should().OnlyContain(button => !button.HasAttribute("disabled"));
    }

    [Fact(DisplayName = "Game date page should say the change failed when the api cannot be reached")]
    public void Test8()
    {
        Given("the api goes away after the page loads");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Calendar = () => Task.FromResult(Shifted) });
        var cut = Render<Calendar>();

        When("I go back to today");
        cut.FindAll("button").Single(button => button.TextContent == "Back to today").Click();

        Then("I expect an alert that the date could not be changed");
        cut.Find("[role=alert]").TextContent.Should().Be("Could not change the game date. Is the API running?");
    }

    [Fact(DisplayName = "Game date page should alert when the api is unreachable")]
    public void Test9()
    {
        Given("the api is unreachable");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient());

        When("I show the game date page");
        var cut = Render<Calendar>();

        Then("I expect an alert saying the game date could not be loaded");
        cut.Find("[role=alert]").TextContent.Should().Contain("Could not load the game date");
    }

    [Fact(DisplayName = "Game date page should announce that it is loading when the api has not responded yet")]
    public void Test10()
    {
        Given("the api has not responded yet");
        var response = new TaskCompletionSource<GameCalendarStatus>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Calendar = () => response.Task });

        When("I show the game date page");
        var cut = Render<Calendar>();

        Then("I expect a loading status");
        cut.Find("[role=status]").TextContent.Should().Be("Loading the game date…");
    }
}
