using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Missions;

public class MissionLogTests
{
    private static readonly MissionMasterInfo LoginSeven = Mission(1, MissionTypes.LoginCount, 7);
    private static readonly MissionMasterInfo LoginFourteen = Mission(2, MissionTypes.LoginCount, 14);
    private static readonly MissionMasterInfo Collection = Mission(4, MissionTypes.CharacterCollection, 5);

    [Fact(DisplayName = "Mission log should keep a mission in progress when its count is below the goal")]
    public void Test1()
    {
        Given("an empty log");
        var log = MissionLog.Empty;

        When("I count 6 logins");
        log.Count(LoginSeven, 6);

        Then("I expect progress at 6");
        log.StateOf(LoginSeven).Should().Be(new MissionRecord(1, 6, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Mission log should clear a mission when its count reaches the goal, and keep counting past it")]
    public void Test2()
    {
        Given("6 logins counted");
        var log = MissionLog.Empty;
        log.Count(LoginSeven, 6);

        When("I count 3 more");
        log.Count(LoginSeven, 3);

        Then("I expect it cleared at 9, shown as 7 of 7");
        var cleared = log.StateOf(LoginSeven);
        cleared.Should().Be(new MissionRecord(1, 9, MissionStatus.Clear));
        cleared.ToProgress(LoginSeven.Goal).Progress.Should().Be(7);
    }

    [Fact(DisplayName = "Mission log should receive a cleared mission")]
    public void Test3()
    {
        Given("9 logins counted");
        var log = MissionLog.Empty;
        log.Count(LoginSeven, 9);

        When("I receive the mission");
        var received = log.Receive(LoginSeven);

        Then("I expect it received at 9");
        received.Should().BeTrue();
        log.StateOf(LoginSeven).Should().Be(new MissionRecord(1, 9, MissionStatus.Received));
    }

    [Fact(DisplayName = "Mission log should stop counting a mission once it is received")]
    public void Test4()
    {
        Given("9 logins counted and the mission received");
        var log = MissionLog.Empty;
        log.Count(LoginSeven, 9);
        log.Receive(LoginSeven);

        When("I count another login");
        log.Count(LoginSeven, 1);

        Then("I expect it still received at 9");
        log.StateOf(LoginSeven).Should().Be(new MissionRecord(1, 9, MissionStatus.Received));
    }

    [Fact(DisplayName = "Mission log should refuse to receive a mission that is not cleared")]
    public void Test5()
    {
        When("I receive a mission at 1 of 7");
        var log = MissionLog.Empty;
        log.Count(LoginSeven, 1);

        Then("I expect no receipt");
        log.Receive(LoginSeven).Should().BeFalse();
        log.StateOf(LoginSeven).Status.Should().Be(MissionStatus.Progress);
    }

    [Fact(DisplayName = "Mission log should carry the count into the next step of a chain when it counts the same thing")]
    public void Test6()
    {
        Given("9 logins received");
        var log = MissionLog.Empty;
        log.Count(LoginSeven, 9);
        log.Receive(LoginSeven);

        When("the 14-day login mission opens after it");
        log.Open(LoginFourteen, LoginSeven);

        Then("I expect the login mission at 9");
        log.StateOf(LoginFourteen).Count.Should().Be(9);
    }

    [Fact(DisplayName = "Mission log should start the next step of a chain at zero when it counts something else")]
    public void Test7()
    {
        Given("9 logins received");
        var log = MissionLog.Empty;
        log.Count(LoginSeven, 9);
        log.Receive(LoginSeven);

        When("a collection mission opens after it");
        log.Open(Collection, LoginSeven);

        Then("I expect the collection mission at 0");
        log.StateOf(Collection).Count.Should().Be(0);
    }

    [Fact(DisplayName = "Mission log should keep a measured mission cleared when the measure drops")]
    public void Test8()
    {
        Given("5 characters collected");
        var log = MissionLog.Empty;
        log.Measure(Collection, 5);

        When("the player sells two of them");
        log.Measure(Collection, 3);

        Then("I expect the mission still cleared at 5");
        log.StateOf(Collection).Should().Be(new MissionRecord(4, 5, MissionStatus.Clear));
    }

    [Fact(DisplayName = "Mission log should not start a new day before the region's 4 am")]
    public void Test9()
    {
        Given("a log seen at 11:00 UTC, which is 3 am in the Americas, with a daily record");
        var seenAt = new DateTimeOffset(2026, 12, 13, 11, 0, 0, TimeSpan.Zero);
        var log = new MissionLog([new MissionRecord(9, 1, MissionStatus.Clear), new MissionRecord(3, 4, MissionStatus.Progress)], [], seenAt);

        When("I start the day at 11:59 UTC");
        var early = log.StartDay(seenAt.AddMinutes(59), GameRegion.Americas, id => id == 9);

        Then("I expect no new day, and both records kept");
        early.Should().BeFalse();
        log.Records.Select(record => record.MasterMissionId).Should().Equal(9, 3);
    }

    [Fact(DisplayName = "Mission log should start a new day after the region's 4 am, and then drop the daily records")]
    public void Test10()
    {
        Given("a log seen at 11:00 UTC, which is 3 am in the Americas, with a daily record, and checked again at 11:59");
        var seenAt = new DateTimeOffset(2026, 12, 13, 11, 0, 0, TimeSpan.Zero);
        var log = new MissionLog([new MissionRecord(9, 1, MissionStatus.Clear), new MissionRecord(3, 4, MissionStatus.Progress)], [], seenAt);
        log.StartDay(seenAt.AddMinutes(59), GameRegion.Americas, id => id == 9);

        When("I start the day at 12:00 UTC");
        var late = log.StartDay(seenAt.AddHours(1), GameRegion.Americas, id => id == 9);

        Then("I expect a new day, dropping the daily record and keeping the rest");
        late.Should().BeTrue();
        log.Records.Select(record => record.MasterMissionId).Should().Equal(3);
        log.TakeTouched().Should().Equal(9);
        log.LastSeenAt.Should().Be(seenAt.AddHours(1));
    }

    private static MissionMasterInfo Mission(long id, int type, int goal) =>
        new(id, MissionMasterInfo.NormalCategory, type, 0, goal, string.Empty, string.Empty, 0, 1, ReleaseWindow.Always);
}
