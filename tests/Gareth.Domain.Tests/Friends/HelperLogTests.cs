using Gareth.Domain.Friends;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Friends;

public class HelperLogTests
{
    private static readonly AccountNumber Riesz = AccountNumber.From(2);
    private static readonly AccountNumber Duran = AccountNumber.From(3);
    private static readonly GameRegion Region = GameRegion.Europe;

    [Fact(DisplayName = "Helper log should count a friend's helper as used later the same game day")]
    public void Test1()
    {
        Given("Riesz's helper was used this morning");
        var log = HelperLog.Empty;
        log.Record([Riesz], Defaults.UtcNow, Region);

        When("I ask for Riesz's uses later today");
        var uses = log.UsesOf(Riesz, Defaults.UtcNow.AddHours(12), Region);

        Then("I expect Riesz used once");
        uses.Should().Be(1);
    }

    [Fact(DisplayName = "Helper log should count a friend's helper as unused when only another friend's helper was used")]
    public void Test2()
    {
        Given("Riesz's helper was used this morning");
        var log = HelperLog.Empty;
        log.Record([Riesz], Defaults.UtcNow, Region);

        When("I ask for Duran's uses today");
        var uses = log.UsesOf(Duran, Defaults.UtcNow, Region);

        Then("I expect Duran never used");
        uses.Should().Be(0);
    }

    [Fact(DisplayName = "Helper log should count a friend's helper as used until just before the game day changes")]
    public void Test3()
    {
        Given("Riesz's helper was used this morning");
        var log = HelperLog.Empty;
        log.Record([Riesz], Defaults.UtcNow, Region);

        When("I ask for Riesz's uses a second before the next day change");
        var uses = log.UsesOf(Riesz, NextDayChange().AddSeconds(-1), Region);

        Then("I expect Riesz used once");
        uses.Should().Be(1);
    }

    [Fact(DisplayName = "Helper log should count a friend's helper as free again when the game day changes")]
    public void Test4()
    {
        Given("Riesz's helper was used this morning");
        var log = HelperLog.Empty;
        log.Record([Riesz], Defaults.UtcNow, Region);

        When("I ask for Riesz's uses at the next day change");
        var uses = log.UsesOf(Riesz, NextDayChange(), Region);

        Then("I expect Riesz free");
        uses.Should().Be(0);
    }

    [Fact(DisplayName = "Helper log should add a second use when a helper is used again on the same day")]
    public void Test5()
    {
        Given("Riesz's and Duran's helpers were used today, and Riesz's again an hour later");
        var log = HelperLog.Empty;
        log.Record([Riesz, Duran], Defaults.UtcNow, Region);
        log.Record([Riesz], Defaults.UtcNow.AddHours(1), Region);

        When("I ask for Riesz's uses later today");
        var uses = log.UsesOf(Riesz, Defaults.UtcNow.AddHours(2), Region);

        Then("I expect two uses today");
        uses.Should().Be(2);
    }

    [Fact(DisplayName = "Helper log should start again on a new day and drop the days that have passed")]
    public void Test6()
    {
        Given("Riesz's and Duran's helpers were used today, and Riesz's again an hour later");
        var log = HelperLog.Empty;
        log.Record([Riesz, Duran], Defaults.UtcNow, Region);
        log.Record([Riesz], Defaults.UtcNow.AddHours(1), Region);

        When("Riesz's helper is used once more tomorrow");
        log.Record([Riesz], NextDayChange(), Region);

        Then("I expect one use tomorrow, and yesterday's uses gone from the log");
        log.Uses.Should().ContainSingle().Which.Should().Be(new HelperUse(Riesz, 1, NextDayChange()));
    }

    [Fact(DisplayName = "Helper log should leave the log alone when no helper came")]
    public void Test7()
    {
        Given("an empty log");
        var log = HelperLog.Empty;

        When("a quest starts with no helper");
        log.Record([], Defaults.UtcNow, Region);

        Then("I expect nothing recorded");
        log.Uses.Should().BeEmpty();
    }

    [Fact(DisplayName = "Helper log should record each friend once per quest and no more than three")]
    public void Test8()
    {
        Given("an empty log");
        var log = HelperLog.Empty;

        When("a quest names Riesz twice and four other friends");
        log.Record([Riesz, Riesz, Duran, AccountNumber.From(4), AccountNumber.From(5)], Defaults.UtcNow, Region);

        Then("I expect Riesz once with the next two friends");
        log.Uses.Select(use => (use.Friend.Value, use.Count)).Should().Equal((2L, 1), (3L, 1), (4L, 1));
    }

    private static DateTimeOffset NextDayChange() => new(2026, 12, 14, 4, 0, 0, TimeSpan.Zero);
}
