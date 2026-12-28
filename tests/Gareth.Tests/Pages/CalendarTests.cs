using System.Net;
using Gareth.Components.Pages;
using Gareth.Services;
using Gareth.Shared;
using Gareth.Tests.Screens;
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

    private static readonly ScheduledHarvestSummary ReleaseHarvest = new(
        50000001, "Release Celebration Harvest",
        new DateTimeOffset(2022, 4, 27, 6, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 5, 31, 5, 59, 59, TimeSpan.Zero), true, true);

    private static readonly ScheduledHarvestSummary JuneHarvest = new(
        50000002, "Marks of Mana Harvest",
        new DateTimeOffset(2022, 6, 1, 6, 0, 0, TimeSpan.Zero), new DateTimeOffset(2022, 6, 30, 5, 59, 59, TimeSpan.Zero), false, true);

    private static readonly GameCalendarStatus Shifted = new(236, new DateOnly(2022, 5, 24), [StoryEvent, RankedEvent, ShortEvent])
    {
        Harvests = [ReleaseHarvest, JuneHarvest],
    };

    private static readonly GameCalendarStatus Today = new(0, new DateOnly(2026, 12, 21), [StoryEvent])
    {
        Harvests = [ReleaseHarvest with { IsOpen = false }, JuneHarvest],
    };

    private static readonly GameCalendarStatus Replaying = Shifted with { StartsOverAt = new DateTimeOffset(2027, 11, 22, 6, 0, 0, TimeSpan.Zero) };

    public CalendarTests() => Services.AddSingleton(TimeProvider.System);

    [Fact(DisplayName = "Game date page should show the date the game shows and how many weeks back it is, and that it is not replaying")]
    public void Test1()
    {
        Given("the server shows the game a date 236 weeks back");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Calendar = () => Task.FromResult(Shifted) });

        When("I show the game date page");
        var screen = this.Show<Calendar>();

        Then("I expect the date in words, the weeks back and the replay off");
        screen.Facts.Should().Equal(("The game shows", "Tuesday 24 May 2022"), ("Weeks back", "236 weeks"), ("Replay", "Off"));
    }

    [Fact(DisplayName = "Game date page should say the date is today's, and offer no way back to it, when the game shows today")]
    public void Test2()
    {
        Given("the server shows the game today's date");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Calendar = () => Task.FromResult(Today) });

        When("I show the game date page");
        var screen = this.Show<Calendar>();

        Then("I expect today's date to be named and no back to today button");
        screen.Facts.Should().Contain(("Weeks back", "None: today's date"));
        screen.Buttons.Should().NotContain("Back to today");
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
        var screen = this.Show<Calendar>();

        Given("25 May 2022 chosen");
        screen.Type("Show the game this date", "2022-05-25");

        When("I set it");
        screen.Press("Set date");

        Then("I expect the date sent and the new date confirmed");
        sent.Should().Equal("2022-05-25");
        screen.Status.Should().Be("The game now shows 2022-05-24.");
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
        var screen = this.Show<Calendar>();

        When("I go back to today");
        screen.Press("Back to today");

        Then("I expect today asked for and today's date confirmed");
        sent.Should().Equal(GameDateChange.Today);
        screen.Status.Should().Be("The game now shows 2026-12-21.");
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
        var screen = this.Show<Calendar>();

        When("I open it");
        screen.Press("Open Story event 1");

        Then("I expect its episode asked for and the event named as open");
        opened.Should().Equal(StoryEvent.MasterQuestEpisodeId);
        screen.Status.Should().Be("The game now shows 2022-05-24, and Story event 1 is open.");
    }

    [Fact(DisplayName = "Game date page should mark open events, and say when an event cannot be opened today")]
    public void Test6()
    {
        Given("the server shows the game a date with one event open and one that cannot open today");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Calendar = () => Task.FromResult(Shifted) });

        When("I show the game date page");
        var screen = this.Show<Calendar>();

        Then("I expect an open button only for the event that is closed and can open");
        screen.Section("Events").Table.Rows.Select(row => (Name: row[0], Closes: row[2], Now: row[3], Action: row[4])).Should().Equal(
            ("Story event 1", "2022-05-31", string.Empty, "Open"),
            ("Ranked event, May 2022", "2022-05-31", "Open", string.Empty),
            ("Gift quest, July 2022 (part 1)", "Never", string.Empty, "Not today"));
        screen.Section("Events").Buttons.Should().Equal("Open Story event 1");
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
        var screen = this.Show<Calendar>();

        Given("1 January 1900 chosen");
        screen.Type("Show the game this date", "1900-01-01");

        When("I set the date");
        screen.Press("Set date");

        Then("I expect the reason as an alert, and the buttons usable again");
        screen.Alert.Should().Be("1900-01-01 is not a date the game can show.");
        screen.EnabledButtons.Should().Equal(screen.Buttons);
    }

    [Fact(DisplayName = "Game date page should say the change failed when the api cannot be reached")]
    public void Test8()
    {
        Given("the api goes away after the page loads");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Calendar = () => Task.FromResult(Shifted) });
        var screen = this.Show<Calendar>();

        When("I go back to today");
        screen.Press("Back to today");

        Then("I expect an alert that the date could not be changed");
        screen.Alert.Should().Be("Could not change the game date. Is the API running?");
    }

    [Fact(DisplayName = "Game date page should alert when the api is unreachable")]
    public void Test9()
    {
        Given("the api is unreachable");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient());

        When("I show the game date page");
        var screen = this.Show<Calendar>();

        Then("I expect an alert saying the game date could not be loaded");
        screen.Alert.Should().Contain("Could not load the game date");
    }

    [Fact(DisplayName = "Game date page should announce that it is loading when the api has not responded yet")]
    public void Test10()
    {
        Given("the api has not responded yet");
        var response = new TaskCompletionSource<GameCalendarStatus>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Calendar = () => response.Task });

        When("I show the game date page");
        var screen = this.Show<Calendar>();

        Then("I expect a loading status");
        screen.Status.Should().Be("Loading the game date…");
    }

    [Fact(DisplayName = "Game date page should say when the replay starts over while it is on")]
    public void Test11()
    {
        Given("the server replays the original year");
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Calendar = () => Task.FromResult(Replaying) });

        When("I show the game date page");
        var screen = this.Show<Calendar>();

        Then("I expect the day it starts over, and a button to start it again now");
        screen.Facts.Should().Contain(("Replay", "Starts over 22 Nov 2027"));
        screen.Section("Replay the original year").Buttons.Should().Equal("Start again from launch");
    }

    [Fact(DisplayName = "Game date page should start the replay from launch and confirm the date")]
    public void Test12()
    {
        Given("the server shows today and can replay");
        var replays = 0;
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Calendar = () => Task.FromResult(Today),
            ReplayFromLaunch = () =>
            {
                replays++;
                return Task.FromResult(Replaying);
            },
        });
        var screen = this.Show<Calendar>();

        When("I start the replay");
        screen.Press("Replay from launch");

        Then("I expect it asked for once, and the page to show it on");
        replays.Should().Be(1);
        screen.Status.Should().Be("The game now shows 2022-05-24.");
        screen.Facts.Should().Contain(("Replay", "Starts over 22 Nov 2027"));
    }

    [Fact(DisplayName = "Game date page should list the harvests, and open one and say it is open")]
    public void Test13()
    {
        Given("the server shows a date with the release harvest open");
        var opened = new List<long>();
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient
        {
            Calendar = () => Task.FromResult(Shifted),
            OpenHarvest = shop =>
            {
                opened.Add(shop);
                return Task.FromResult(Shifted with { GameDate = new DateOnly(2022, 6, 5) });
            },
        });
        var screen = this.Show<Calendar>();

        Given("the harvests are listed with only the closed one able to open");
        screen.Section("Harvests").Table.Rows.Select(row => (Name: row[0], Opens: row[1], Now: row[3], Action: row[4])).Should().Equal(
            ("Release Celebration Harvest", "2022-04-27", "Open", string.Empty),
            ("Marks of Mana Harvest", "2022-06-01", string.Empty, "Open"));

        When("I open the closed one");
        screen.Press("Open Marks of Mana Harvest");

        Then("I expect its shop asked for and the harvest named as open");
        opened.Should().Equal(50000002);
        screen.Status.Should().Be("The game now shows 2022-06-05, and Marks of Mana Harvest is open.");
    }

    [Theory(DisplayName = "Game date page should warn that players cannot spend crystals on allies only when no harvest is open: ")]
    [InlineData("none open", false, true)]
    [InlineData("one open", true, false)]
    public void Test14(string _, bool isOpen, bool expectsWarning)
    {
        Given("the server has one harvest");
        var status = Today with { Harvests = [ReleaseHarvest with { IsOpen = isOpen }] };
        Services.AddSingleton<IGarethApiClient>(new StubGarethApiClient { Calendar = () => Task.FromResult(status) });

        When("I show the game date page");
        var screen = this.Show<Calendar>();

        Then("I expect the warning only when nothing is open");
        screen.Text.Contains("No harvest that takes Spirit Crystals is open on this date", StringComparison.Ordinal).Should().Be(expectsWarning);
    }
}
