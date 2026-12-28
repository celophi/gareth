using Gareth.Domain.Inventories;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Players;

public sealed class PlayerLoginDaysTests
{
    private const long SevenId = 8001010001;
    private const long FourteenId = 8001010002;
    private const long ThirtyId = 8001010003;
    private static readonly DateTimeOffset SeenAt = Defaults.UtcNow;

    [Fact(DisplayName = "Editing login days should advance the active normal mission and keep received rewards claimed")]
    public void Test1()
    {
        Given("the seven- and fourteen-day missions were received and the thirty-day mission is active at 14");
        var player = WithMissions(
            new MissionRecord(SevenId, 14, MissionStatus.Received),
            new MissionRecord(FourteenId, 14, MissionStatus.Received),
            new MissionRecord(ThirtyId, 14, MissionStatus.Progress));
        var masterData = MasterData();

        When("I raise the login days to 30");
        var changed = player.EditLoginDays(new BalanceEdit(14, 30), masterData);

        Then("I expect the thirty-day reward ready without changing claimed missions or the day marker");
        changed.Should().BeTrue();
        player.LoginDays(masterData).Should().Be(30);
        player.MissionRecords.Should().Contain(new MissionRecord(SevenId, 14, MissionStatus.Received));
        player.MissionRecords.Should().Contain(new MissionRecord(FourteenId, 14, MissionStatus.Received));
        player.MissionRecords.Should().Contain(new MissionRecord(ThirtyId, 30, MissionStatus.Clear));
        player.MissionsSeenAt.Should().Be(SeenAt);
    }

    [Fact(DisplayName = "Editing login days should clear the first mission without prematurely opening the next")]
    public void Test2()
    {
        Given("the first login mission is at six days");
        var player = WithMissions(new MissionRecord(SevenId, 6, MissionStatus.Progress));
        var masterData = MasterData();

        When("I raise login days to fourteen");
        player.EditLoginDays(new BalanceEdit(6, 14), masterData);

        Then("I expect the first mission ready to claim and its chain still unopened");
        player.MissionRecords.Should().Contain(new MissionRecord(SevenId, 14, MissionStatus.Clear));
        player.MissionRecords.Should().NotContain(record => record.MasterMissionId == FourteenId);
        player.MissionsSeenAt.Should().Be(SeenAt);
    }

    [Theory(DisplayName = "Editing login days should reject a change when ")]
    [InlineData("the displayed count is stale", 5, 14, GameErrorType.AccountBalanceChanged)]
    [InlineData("the new count is lower", 6, 5, GameErrorType.LoginDaysInvalid)]
    [InlineData("the new count is negative", 6, -1, GameErrorType.LoginDaysInvalid)]
    [InlineData("the new count exceeds the limit", 6, 10_000, GameErrorType.LoginDaysInvalid)]
    public void Test3(string _, int expected, int amount, GameErrorType error)
    {
        Given("the first login mission is at six days");
        var player = WithMissions(new MissionRecord(SevenId, 6, MissionStatus.Progress));

        When("I submit an invalid or stale edit");
        var change = () => player.EditLoginDays(new BalanceEdit(expected, amount), MasterData());

        Then("I expect the count to remain six");
        change.Should().Throw<GameException>().Which.ErrorType.Should().Be(error);
        player.MissionRecords.Should().Contain(new MissionRecord(SevenId, 6, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Editing login days should keep the final claimed mission claimed")]
    public void Test4()
    {
        Given("all known normal login rewards have been received");
        var player = WithMissions(
            new MissionRecord(SevenId, 7, MissionStatus.Received),
            new MissionRecord(FourteenId, 14, MissionStatus.Received),
            new MissionRecord(ThirtyId, 30, MissionStatus.Received));
        var masterData = MasterData();

        When("I raise the lifetime count beyond the last reward");
        player.EditLoginDays(new BalanceEdit(30, 40), masterData);

        Then("I expect the count to rise without reopening the claimed reward");
        player.LoginDays(masterData).Should().Be(40);
        player.MissionRecords.Should().Contain(new MissionRecord(ThirtyId, 40, MissionStatus.Received));
    }

    [Fact(DisplayName = "Editing login days should ignore unrelated login mission counters")]
    public void Test5()
    {
        Given("a normal login mission of a campaign has its own count");
        var player = WithMissions(
            new MissionRecord(SevenId, 6, MissionStatus.Progress),
            new MissionRecord(8001013306, 21, MissionStatus.Clear));
        var masterData = MasterData(
            new MissionMasterInfo(8001013306, MissionMasterInfo.NormalCategory, MissionTypes.LoginCount, 0, 1, "", "", 0, 0, new ReleaseWindow(new DateTime(2022, 6, 1, 6, 0, 0), null, false)));

        Given("the lifetime login count is read");
        var before = player.LoginDays(masterData);

        When("I raise the lifetime login count");
        player.EditLoginDays(new BalanceEdit(6, 14), masterData);

        Then("I expect only the lifetime login mission to change");
        before.Should().Be(6);
        player.MissionRecords.Should().Contain(new MissionRecord(SevenId, 14, MissionStatus.Clear));
        player.MissionRecords.Should().Contain(new MissionRecord(8001013306, 21, MissionStatus.Clear));
    }

    [Fact(DisplayName = "Editing login days to the displayed count should leave the player unchanged")]
    public void Test6()
    {
        Given("the active login mission is at fourteen days");
        var player = WithMissions(new MissionRecord(SevenId, 14, MissionStatus.Clear));

        When("I save the same login day count");
        var changed = player.EditLoginDays(new BalanceEdit(14, 14), MasterData());

        Then("I expect no change");
        changed.Should().BeFalse();
        player.MissionRecords.Should().ContainSingle().Which.Should().Be(new MissionRecord(SevenId, 14, MissionStatus.Clear));
    }

    [Fact(DisplayName = "Editing login days should require the normal login mission data")]
    public void Test7()
    {
        Given("the server has no normal login mission data");
        var player = WithMissions();
        var masterData = new Mock<IMasterDataProvider> { DefaultValueProvider = EmptyListDefaultValueProvider.Instance }.Object;

        When("I try to raise login days");
        var change = () => player.EditLoginDays(new BalanceEdit(0, 14), masterData);

        Then("I expect the missing data error and no new mission");
        change.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.MasterDataMissing);
        player.MissionRecords.Should().BeEmpty();
    }

    [Fact(DisplayName = "Login days should keep counting after every login reward is received")]
    public void Test8()
    {
        Given("all known normal login rewards have been received at 30 days");
        var player = WithMissions(
            new MissionRecord(SevenId, 7, MissionStatus.Received),
            new MissionRecord(FourteenId, 14, MissionStatus.Received),
            new MissionRecord(ThirtyId, 30, MissionStatus.Received));
        var masterData = MasterData();

        When("the player logs in the next day");
        var sent = player.RefreshMissions(masterData, SeenAt.AddDays(1));

        Then("I expect 31 login days, the reward still received, and the game told of 30 out of 30");
        player.LoginDays(masterData).Should().Be(31);
        player.MissionRecords.Should().Contain(new MissionRecord(ThirtyId, 31, MissionStatus.Received));
        sent.Should().Contain(new MissionProgress(ThirtyId, 30, MissionStatus.Received));
    }

    private static Player WithMissions(params MissionRecord[] records) =>
        TestPlayers.With(parts => parts with { MissionLog = new MissionLog(records, [], SeenAt) });

    private static IMasterDataProvider MasterData(params MissionMasterInfo[] extra)
    {
        MissionMasterInfo[] missions =
        [
            LoginMission(SevenId, 7),
            LoginMission(FourteenId, 14, SevenId),
            LoginMission(ThirtyId, 30, FourteenId),
            .. extra,
        ];
        var provider = new Mock<IMasterDataProvider> { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
        provider.Setup(data => data.Missions).Returns(missions);
        provider.Setup(data => data.FindMission(It.IsAny<long>()))
            .Returns((long id) => missions.FirstOrDefault(mission => mission.MasterMissionId == id));
        return provider.Object;
    }

    private static MissionMasterInfo LoginMission(long id, int goal, long trigger = 0) =>
        new(id, MissionMasterInfo.NormalCategory, MissionTypes.LoginCount, trigger, goal, "", "", 0, 0, ReleaseWindow.Always);
}
