using System.Globalization;
using Gareth.Domain.Exchanges;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Exchanges;

public class ExchangeRecordTests
{
    private const int NoReset = 0;
    private const int DailyReset = 1;
    private const int WeeklyReset = 2;
    private const int MonthlyReset = 3;

    [Theory(DisplayName = "Exchange record should count an exchange made ")]
    [InlineData("on the same game day, for a daily reset", DailyReset, "2026-12-13T12:00:00Z", "2026-12-14T11:59:59Z", 2)]
    [InlineData("on the game day before, for a daily reset", DailyReset, "2026-12-13T11:59:59Z", "2026-12-13T12:00:00Z", 0)]
    [InlineData("on the Friday that starts the week, for a weekly reset", WeeklyReset, "2026-12-11T12:00:00Z", "2026-12-18T11:59:59Z", 2)]
    [InlineData("on the Thursday before, for a weekly reset", WeeklyReset, "2026-12-11T11:59:59Z", "2026-12-11T12:00:00Z", 0)]
    [InlineData("on the first game day of the month, for a monthly reset", MonthlyReset, "2026-12-01T12:00:00Z", "2026-12-31T23:00:00Z", 2)]
    [InlineData("on the last game day of the month before, for a monthly reset", MonthlyReset, "2026-12-01T11:59:59Z", "2026-12-01T12:00:00Z", 0)]
    [InlineData("long ago, when it never resets", NoReset, "2022-04-01T00:00:00Z", "2026-12-13T09:30:00Z", 2)]
    public void Test1(string _, int resetType, string countedAt, string now, int expected)
    {
        Given("two exchanges counted at that time");
        var record = new ExchangeRecord(42030001001, 2, DateTimeOffset.Parse(countedAt, CultureInfo.InvariantCulture));

        When("I count them now");
        var count = record.CountAt(resetType, DateTimeOffset.Parse(now, CultureInfo.InvariantCulture), GameRegion.Americas);

        Then("I expect the count");
        count.Should().Be(expected);
    }

    [Theory(DisplayName = "Exchange record should reset a daily exchange at 4 am in the player's region, for ")]
    [InlineData("Europe, at 04:00 UTC", "eu", "2026-12-14T03:59:59Z", "2026-12-14T04:00:00Z")]
    [InlineData("Asia Pacific, at 19:00 UTC", "ap", "2026-12-13T18:59:59Z", "2026-12-13T19:00:00Z")]
    public void Test2(string _, string regionCode, string countedAt, string now)
    {
        Given("two daily exchanges counted one second before the region's day changes");
        var region = GameRegion.FromCode(regionCode)!;
        var record = new ExchangeRecord(42030001001, 2, DateTimeOffset.Parse(countedAt, CultureInfo.InvariantCulture));

        When("I count them as the day changes");
        var count = record.CountAt(DailyReset, DateTimeOffset.Parse(now, CultureInfo.InvariantCulture), region);

        Then("I expect them reset");
        count.Should().Be(0);
    }
}
