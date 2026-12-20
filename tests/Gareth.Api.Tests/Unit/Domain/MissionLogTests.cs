using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Domain;

public class MissionLogTests
{
    private static readonly MissionMasterInfo LoginSeven = Mission(1, MissionTypes.LoginCount, 7);
    private static readonly MissionMasterInfo LoginFourteen = Mission(2, MissionTypes.LoginCount, 14);
    private static readonly MissionMasterInfo Collection = Mission(4, MissionTypes.CharacterCollection, 5);

    [Fact(DisplayName = "Mission log should clear a mission when its count reaches the goal, and keep counting until it is received")]
    public void Test1()
    {
        Given("an empty log");
        var log = MissionLog.Empty;

        When("I count 6 logins, then 3 more, then receive it and count again");
        log.Count(LoginSeven, 6);
        var before = log.StateOf(LoginSeven);
        log.Count(LoginSeven, 3);
        var cleared = log.StateOf(LoginSeven);
        log.Receive(LoginSeven).Should().BeTrue();
        log.Count(LoginSeven, 1);

        Then("I expect progress at 6, then cleared at 9, then received and no longer counted");
        before.Should().Be(new MissionRecord(1, 6, MissionStatus.Progress));
        cleared.Should().Be(new MissionRecord(1, 9, MissionStatus.Clear));
        log.StateOf(LoginSeven).Should().Be(new MissionRecord(1, 9, MissionStatus.Received));
        cleared.ToProgress(LoginSeven.Goal).Progress.Should().Be(7);
    }

    [Fact(DisplayName = "Mission log should refuse to receive a mission that is not cleared")]
    public void Test2()
    {
        When("I receive a mission at 1 of 7");
        var log = MissionLog.Empty;
        log.Count(LoginSeven, 1);

        Then("I expect no receipt");
        log.Receive(LoginSeven).Should().BeFalse();
        log.StateOf(LoginSeven).Status.Should().Be(MissionStatus.Progress);
    }

    [Fact(DisplayName = "Mission log should carry the count into the next step of a chain only when it counts the same thing")]
    public void Test3()
    {
        Given("9 logins received");
        var log = MissionLog.Empty;
        log.Count(LoginSeven, 9);
        log.Receive(LoginSeven);

        When("the 14-day login mission and a collection mission open after it");
        log.Open(LoginFourteen, LoginSeven);
        log.Open(Collection, LoginSeven);

        Then("I expect the login mission at 9 and the collection mission at 0");
        log.StateOf(LoginFourteen).Count.Should().Be(9);
        log.StateOf(Collection).Count.Should().Be(0);
    }

    [Fact(DisplayName = "Mission log should keep a measured mission cleared when the measure drops")]
    public void Test4()
    {
        Given("5 characters collected");
        var log = MissionLog.Empty;
        log.Measure(Collection, 5);

        When("the player sells two of them");
        log.Measure(Collection, 3);

        Then("I expect the mission still cleared at 5");
        log.StateOf(Collection).Should().Be(new MissionRecord(4, 5, MissionStatus.Clear));
    }

    [Fact(DisplayName = "Mission log should start a new day only after the region's 4 am, and then drop the daily records")]
    public void Test5()
    {
        Given("a log seen at 11:00 UTC, which is 3 am in the Americas, with a daily record");
        var seenAt = new DateTimeOffset(2026, 12, 13, 11, 0, 0, TimeSpan.Zero);
        var log = new MissionLog([new MissionRecord(9, 1, MissionStatus.Clear), new MissionRecord(3, 4, MissionStatus.Progress)], [], seenAt);

        When("I start the day at 11:59 and at 12:00 UTC");
        var early = log.StartDay(seenAt.AddMinutes(59), GameRegion.Americas, id => id == 9);
        var late = log.StartDay(seenAt.AddHours(1), GameRegion.Americas, id => id == 9);

        Then("I expect only the second to start a new day, dropping the daily record and keeping the rest");
        early.Should().BeFalse();
        late.Should().BeTrue();
        log.Records.Select(record => record.MasterMissionId).Should().Equal(3);
        log.TakeTouched().Should().Equal(9);
        log.LastSeenAt.Should().Be(seenAt.AddHours(1));
    }

    private static MissionMasterInfo Mission(long id, int type, int goal) =>
        new(id, MissionMasterInfo.NormalCategory, type, 0, goal, string.Empty, string.Empty, 0, 1, ReleaseWindow.Always);
}
