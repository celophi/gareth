using Gareth.Domain.Friends;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Friends;

public class HelperLogTests
{
    private static readonly AccountNumber Riesz = AccountNumber.From(2);
    private static readonly AccountNumber Duran = AccountNumber.From(3);
    private static readonly GameRegion Region = GameRegion.Europe;

    [Fact(DisplayName = "Helper log should count a friend's helper as used for the rest of the game day, and free again after the day changes")]
    public void Test1()
    {
        Given("Riesz's helper was used this morning");
        var log = HelperLog.Empty;
        log.Record([Riesz], Defaults.UtcNow, Region);

        When("I ask for Riesz's and Duran's uses later today, and Riesz's just before and just after the next day change");
        var rieszLater = log.UsesOf(Riesz, Defaults.UtcNow.AddHours(12), Region);
        var duran = log.UsesOf(Duran, Defaults.UtcNow, Region);
        var beforeChange = log.UsesOf(Riesz, NextDayChange().AddSeconds(-1), Region);
        var afterChange = log.UsesOf(Riesz, NextDayChange(), Region);

        Then("I expect Riesz used once until the day changes, then free, and Duran never used");
        (rieszLater, duran, beforeChange, afterChange).Should().Be((1, 0, 1, 0));
    }

    [Fact(DisplayName = "Helper log should add a second use on the same day, start again on a new day, and drop the days that have passed")]
    public void Test2()
    {
        Given("Riesz's and Duran's helpers were used today");
        var log = HelperLog.Empty;
        log.Record([Riesz, Duran], Defaults.UtcNow, Region);

        When("Riesz's helper is used again today, then once more tomorrow");
        log.Record([Riesz], Defaults.UtcNow.AddHours(1), Region);
        var twiceToday = log.UsesOf(Riesz, Defaults.UtcNow.AddHours(2), Region);
        log.Record([Riesz], NextDayChange(), Region);

        Then("I expect two uses today, one tomorrow, and yesterday's use of Duran gone from the log");
        twiceToday.Should().Be(2);
        log.Uses.Should().ContainSingle().Which.Should().Be(new HelperUse(Riesz, 1, NextDayChange()));
    }

    [Fact(DisplayName = "Helper log should record each friend once per quest and no more than three, and leave the log alone when no helper came")]
    public void Test3()
    {
        Given("an empty log");
        var log = HelperLog.Empty;

        When("a quest starts with no helper, then one names Riesz twice and four other friends");
        log.Record([], Defaults.UtcNow, Region);
        var afterNone = log.Uses.Count;
        log.Record([Riesz, Riesz, Duran, AccountNumber.From(4), AccountNumber.From(5)], Defaults.UtcNow, Region);

        Then("I expect nothing for the first, and Riesz once with the next two friends for the second");
        afterNone.Should().Be(0);
        log.Uses.Select(use => (use.Friend.Value, use.Count)).Should().Equal((2L, 1), (3L, 1), (4L, 1));
    }

    private static DateTimeOffset NextDayChange() => new(2026, 12, 14, 4, 0, 0, TimeSpan.Zero);
}
