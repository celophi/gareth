using System.Globalization;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.SharedKernel;

public class GameCalendarTests
{
    private static readonly DateTimeOffset Monday = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    [Theory(DisplayName = "Game calendar should show the nearest whole week back from a date ")]
    [InlineData("two days before a Monday", "2022-06-12", 235)]
    [InlineData("on a Monday", "2022-06-13", 235)]
    [InlineData("three days after a Monday", "2022-06-16", 235)]
    [InlineData("four days after a Monday", "2022-06-17", 234)]
    [InlineData("that is today", "2026-12-14", 0)]
    public void Test1(string _, string date, int expectedWeeks)
    {
        When("I ask for a calendar showing the date");
        var calendar = GameCalendar.Showing(DateOnly.Parse(date, CultureInfo.InvariantCulture), Monday);

        Then("I expect the weeks back, and the same weekday as today");
        calendar.Weeks.Should().Be(expectedWeeks);
        calendar.ShownAt(Monday).DayOfWeek.Should().Be(DayOfWeek.Monday);
    }

    [Theory(DisplayName = "Game calendar should refuse to show a date ")]
    [InlineData("in the future", "2026-12-25")]
    [InlineData("over a hundred years ago", "1926-12-14")]
    public void Test2(string _, string date)
    {
        When("I ask for a calendar showing the date");
        var show = () => GameCalendar.Showing(DateOnly.Parse(date, CultureInfo.InvariantCulture), Monday);

        Then("I expect it refused as out of range");
        show.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.GameDateOutOfRange);
    }

    [Fact(DisplayName = "Game calendar should open an event in the first week of its window")]
    public void Test3()
    {
        Given("a story event that opened on Friday 29 April 2022");
        var openAt = new DateTimeOffset(2022, 4, 29, 6, 0, 0, TimeSpan.Zero);
        var closeAt = new DateTimeOffset(2022, 5, 31, 5, 59, 59, TimeSpan.Zero);

        When("I ask for the calendar that opens it");
        var calendar = GameCalendar.Opening(openAt, closeAt, Monday);

        Then("I expect the Monday after it opened");
        calendar!.ShownAt(Monday).Should().Be(new DateTimeOffset(2022, 5, 2, 12, 0, 0, TimeSpan.Zero));
    }

    [Theory(DisplayName = "Game calendar should open no event ")]
    [InlineData("that has not opened yet", "2027-01-01T06:00:00Z", "2027-02-01T05:59:59Z")]
    [InlineData("shorter than a week, when today's weekday is not in it", "2022-07-15T06:00:00Z", "2022-07-16T05:59:59Z")]
    [InlineData("more than a hundred years ago", "1900-01-01T00:00:00Z", null)]
    public void Test4(string _, string openAt, string? closeAt)
    {
        When("I ask for the calendar that opens it");
        var calendar = GameCalendar.Opening(
            DateTimeOffset.Parse(openAt, CultureInfo.InvariantCulture),
            closeAt is null ? null : DateTimeOffset.Parse(closeAt, CultureInfo.InvariantCulture),
            Monday);

        Then("I expect none");
        calendar.Should().BeNull();
    }

    [Fact(DisplayName = "Game calendar should open an event that never closes")]
    public void Test5()
    {
        When("I ask for the calendar that opens an event from 2022 with no end");
        var calendar = GameCalendar.Opening(new DateTimeOffset(2022, 4, 29, 6, 0, 0, TimeSpan.Zero), null, Monday);

        Then("I expect one");
        calendar.Should().NotBeNull();
    }

    [Fact(DisplayName = "Game calendar should move a real time back to the game's clock")]
    public void Test6()
    {
        Given("a calendar two weeks back");
        var calendar = GameCalendar.WeeksBack(2);

        When("I move a real time to the game's clock");
        var shown = calendar.ShownAt(Monday);

        Then("I expect two weeks back");
        shown.Should().Be(Monday.AddDays(-14));
    }

    [Fact(DisplayName = "Game calendar should move a game time forward to the real clock, and leave a time that never comes")]
    public void Test7()
    {
        Given("a calendar two weeks back");
        var calendar = GameCalendar.WeeksBack(2);

        When("I move a game time two weeks back to the real clock");
        var actual = calendar.ActualAt(Monday.AddDays(-14));

        Then("I expect the same time again, and never left as never");
        actual.Should().Be(Monday);
        calendar.ActualAt(DateTime.MaxValue).Should().Be(DateTime.MaxValue);
        calendar.ActualAt(new DateTime(2022, 1, 1, 0, 0, 0, DateTimeKind.Utc)).Should().Be(new DateTime(2022, 1, 15, 0, 0, 0, DateTimeKind.Utc));
    }
}
