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
        var calendar = ServerCalendar.Today.ChangedTo(GameCalendar.WeeksBack(235));

        When("I change it to 235 weeks back again");
        var changed = calendar.ChangedTo(GameCalendar.WeeksBack(235));

        Then("I expect the same calendar");
        changed.Should().BeSameAs(calendar);
    }

    [Fact(DisplayName = "Server calendar should remember the dates it showed before, newest first, once each")]
    public void Test2()
    {
        Given("a server calendar changed from today to 235 weeks back, then to 200");
        var calendar = ServerCalendar.Today.ChangedTo(GameCalendar.WeeksBack(235)).ChangedTo(GameCalendar.WeeksBack(200));

        When("I change it back to today");
        var changed = calendar.ChangedTo(GameCalendar.Today);

        Then("I expect today current, and 200 then 235 weeks back remembered, without today");
        changed.Current.Should().Be(GameCalendar.Today);
        changed.Earlier.Select(earlier => earlier.Weeks).Should().Equal(200, 235);
    }

    [Fact(DisplayName = "Server calendar should remember only the last eight dates it showed")]
    public void Test3()
    {
        When("I change the date ten times");
        var calendar = Enumerable.Range(1, 10).Aggregate(ServerCalendar.Today, (calendar, weeks) => calendar.ChangedTo(GameCalendar.WeeksBack(weeks)));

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
        var calendar = ServerCalendar.Today.ChangedTo(GameCalendar.WeeksBack(235));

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
        var calendar = ServerCalendar.Today.ChangedTo(GameCalendar.WeeksBack(235));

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
        var changed = calendar.ChangedTo(GameCalendar.WeeksBack(235));

        Then("I expect the same version");
        changed.Version.Should().Be(4);
    }
}
