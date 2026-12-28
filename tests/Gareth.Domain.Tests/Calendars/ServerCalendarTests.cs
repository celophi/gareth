using System.Globalization;
using Gareth.Domain.Calendars;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Calendars;

public class ServerCalendarTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    [Fact(DisplayName = "Server calendar should stay the same when changed to the date it shows")]
    public void Test1()
    {
        Given("a server calendar 235 weeks back");
        var calendar = ServerCalendar.Today.ChangedTo(GameCalendar.WeeksBack(235), Now);

        When("I change it to 235 weeks back again");
        var changed = calendar.ChangedTo(GameCalendar.WeeksBack(235), Now);

        Then("I expect the same calendar");
        changed.Should().BeSameAs(calendar);
    }

    [Fact(DisplayName = "Server calendar should remember the dates it showed before, newest first, once each")]
    public void Test2()
    {
        Given("a server calendar changed from today to 235 weeks back, then to 200");
        var calendar = ServerCalendar.Today.ChangedTo(GameCalendar.WeeksBack(235), Now).ChangedTo(GameCalendar.WeeksBack(200), Now);

        When("I change it back to today");
        var changed = calendar.ChangedTo(GameCalendar.Today, Now);

        Then("I expect today current, and 200 then 235 weeks back remembered, without today");
        changed.Current.Should().Be(GameCalendar.Today);
        changed.Earlier.Select(earlier => earlier.Weeks).Should().Equal(200, 235);
    }

    [Fact(DisplayName = "Server calendar should remember only the last eight dates it showed")]
    public void Test3()
    {
        When("I change the date ten times");
        var calendar = Enumerable.Range(1, 10).Aggregate(ServerCalendar.Today, (calendar, weeks) => calendar.ChangedTo(GameCalendar.WeeksBack(weeks), Now));

        Then("I expect the eight before the current one");
        calendar.Current.Weeks.Should().Be(10);
        calendar.Earlier.Select(earlier => earlier.Weeks).Should().Equal(9, 8, 7, 6, 5, 4, 3, 2);
    }

    [Theory(DisplayName = "Server calendar should find the date a request was sent on when it was sent ")]
    [InlineData("on the current date", 235, 235)]
    [InlineData("on a date shown before", 0, 0)]
    [InlineData("on a date shown before, four minutes off", 0, 0, 4)]
    public void Test4(string _, int sentWeeksBack, int expectedWeeks, int minutesOff = 0)
    {
        Given("a server calendar changed from today to 235 weeks back");
        var calendar = ServerCalendar.Today.ChangedTo(GameCalendar.WeeksBack(235), Now);

        When("I ask which date a request was sent on");
        var clock = calendar.ClockOf(GameCalendar.WeeksBack(sentWeeksBack).ShownAt(Now).AddMinutes(minutesOff), Now, Tolerance);

        Then("I expect that date");
        clock!.Weeks.Should().Be(expectedWeeks);
    }

    [Theory(DisplayName = "Server calendar should find no date for a request sent ")]
    [InlineData("on a date never shown", 100, 0)]
    [InlineData("six minutes off the current date", 235, 6)]
    public void Test5(string _, int sentWeeksBack, int minutesOff)
    {
        Given("a server calendar changed from today to 235 weeks back");
        var calendar = ServerCalendar.Today.ChangedTo(GameCalendar.WeeksBack(235), Now);

        When("I ask which date a request was sent on");
        var clock = calendar.ClockOf(GameCalendar.WeeksBack(sentWeeksBack).ShownAt(Now).AddMinutes(minutesOff), Now, Tolerance);

        Then("I expect none");
        clock.Should().BeNull();
    }

    [Fact(DisplayName = "Server calendar should keep the version it was loaded at when its date changes")]
    public void Test6()
    {
        Given("a server calendar loaded at version 4");
        var calendar = ServerCalendar.Today with { Version = 4 };

        When("I change its date");
        var changed = calendar.ChangedTo(GameCalendar.WeeksBack(235), Now);

        Then("I expect the same version");
        changed.Version.Should().Be(4);
    }

    [Fact(DisplayName = "Server calendar should replay from the original launch, about four years back on the same weekday")]
    public void Test7()
    {
        When("I start the replay on Monday 14 December 2026");
        var calendar = ServerCalendar.Today.ReplayingFromLaunch(Now);

        Then("I expect Monday 2 May 2022, starting over when the original game closed, with today remembered");
        calendar.IsReplaying.Should().BeTrue();
        calendar.Current.ShownAt(Now).Should().Be(new DateTimeOffset(2022, 5, 2, 12, 0, 0, TimeSpan.Zero));
        calendar.StartsOverAt.Should().Be(new DateTimeOffset(2027, 12, 27, 6, 0, 0, TimeSpan.Zero));
        calendar.Earlier.Should().Equal(GameCalendar.Today);
    }

    [Theory(DisplayName = "Server calendar should catch up with the replay when the time is ")]
    [InlineData("a second before the original game closed", "2027-12-27T05:59:59Z", "2023-05-15T05:59:59Z")]
    [InlineData("the moment it closed", "2027-12-27T06:00:00Z", "2022-05-02T06:00:00Z")]
    [InlineData("two years later, after the server was off all that time", "2029-12-26T12:00:00Z", "2022-04-27T12:00:00Z")]
    public void Test8(string _, string now, string expectedShown)
    {
        Given("a replay started on 14 December 2026");
        var calendar = ServerCalendar.Today.ReplayingFromLaunch(Now);
        var at = DateTimeOffset.Parse(now, CultureInfo.InvariantCulture);

        When("I catch up with it");
        var caughtUp = calendar.CaughtUpAt(at);

        Then("I expect the date the game shows then, still replaying");
        caughtUp.Current.ShownAt(at).Should().Be(DateTimeOffset.Parse(expectedShown, CultureInfo.InvariantCulture));
        caughtUp.IsReplaying.Should().BeTrue();
    }

    [Fact(DisplayName = "Server calendar should not go back to launch when it is not replaying")]
    public void Test9()
    {
        Given("a server calendar set to May 2022 by hand");
        var calendar = ServerCalendar.Today.ChangedTo(GameCalendar.WeeksBack(241), Now);

        When("I catch up with it three years later");
        var caughtUp = calendar.CaughtUpAt(Now.AddYears(3));

        Then("I expect the same calendar");
        caughtUp.Should().BeSameAs(calendar);
    }

    [Theory(DisplayName = "Server calendar should replay on or stop when an operator chooses ")]
    [InlineData("a date in the original year", 200, true)]
    [InlineData("a date after the original game closed", 100, false)]
    [InlineData("today", 0, false)]
    public void Test10(string _, int weeksBack, bool expectedReplaying)
    {
        Given("a replay started on 14 December 2026");
        var calendar = ServerCalendar.Today.ReplayingFromLaunch(Now);

        When("I choose another date");
        var changed = calendar.ChangedTo(GameCalendar.WeeksBack(weeksBack), Now);

        Then("I expect the date shown, and the replay on or off");
        changed.Current.Weeks.Should().Be(weeksBack);
        changed.IsReplaying.Should().Be(expectedReplaying);
        changed.StartsOverAt.HasValue.Should().Be(expectedReplaying);
    }

    [Theory(DisplayName = "Server calendar should first show ")]
    [InlineData("the original launch on a server without players", false, 241, true)]
    [InlineData("today on a server that already has players", true, 0, false)]
    public void Test11(string _, bool hasPlayers, int expectedWeeks, bool expectedReplaying)
    {
        When("I make the calendar of a server that keeps none");
        var calendar = ServerCalendar.OfServer(hasPlayers, Now);

        Then("I expect the date and whether it replays");
        calendar.Current.Weeks.Should().Be(expectedWeeks);
        calendar.IsReplaying.Should().Be(expectedReplaying);
    }

    [Fact(DisplayName = "Server calendar should refuse to replay when the server's clock is before the original launch")]
    public void Test12()
    {
        When("I start the replay on a clock set to 2020");
        var replay = () => ServerCalendar.Today.ReplayingFromLaunch(new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero));

        Then("I expect it refused");
        replay.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.GameDateOutOfRange);
    }
}
