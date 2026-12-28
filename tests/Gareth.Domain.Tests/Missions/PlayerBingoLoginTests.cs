using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Missions;

public class PlayerBingoLoginTests
{
    private const long NormalLoginId = 8001010001;
    private const long EventLoginId = 8001051170;
    private const long FirstSheetId = 9001;
    private static readonly DateTimeOffset Now = Defaults.UtcNow;

    [Theory(DisplayName = "Newbie Bingo should include previous login days when ")]
    [InlineData("the 14-day cell opens", 8001050065, 14)]
    [InlineData("the 30-day cell opens", 8001050075, 30)]
    public void Test1(string _, long bingoId, int goal)
    {
        Given("nine login days recorded by the normal login mission before this Bingo sheet opens");
        var player = WithLoginDays(9);
        var provider = MasterData(BingoLogin(bingoId, goal));

        When("the player refreshes the current Bingo missions");
        var progress = player.RefreshMissions(provider, Now);

        Then("I expect nine of the requested days shown");
        progress.Single(mission => mission.MasterMissionId == bingoId)
            .Should().Be(new MissionProgress(bingoId, 9, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Newbie Bingo should advance its login progress once per game day")]
    public void Test2()
    {
        Given("nine days recorded and the current Bingo sheet open");
        const long bingoId = 8001050065;
        var player = WithLoginDays(9);
        var provider = MasterData(BingoLogin(bingoId, 14));
        player.RefreshMissions(provider, Now);

        Given("the next game day has been counted");
        var nextDay = player.RefreshMissions(provider, Now.AddDays(1));

        When("the player refreshes again on that day");
        var sameDay = player.RefreshMissions(provider, Now.AddDays(1).AddMinutes(1));

        Then("I expect the day to add one to the Bingo progress");
        nextDay.Single(mission => mission.MasterMissionId == bingoId).Progress.Should().Be(10);
        sameDay.Single(mission => mission.MasterMissionId == bingoId).Progress.Should().Be(10);
    }

    [Fact(DisplayName = "Newbie Bingo should preserve existing login progress when it exceeds the normal mission count")]
    public void Test3()
    {
        Given("a Bingo login cell with eleven days and a normal mission with nine days");
        const long bingoId = 8001050065;
        var player = WithLoginDays(9, new MissionRecord(bingoId, 11, MissionStatus.Progress));
        var provider = MasterData(BingoLogin(bingoId, 14));

        When("the player refreshes their missions");
        var progress = player.RefreshMissions(provider, Now);

        Then("I expect the Bingo progress to stay at eleven days");
        progress.Single(mission => mission.MasterMissionId == bingoId).Progress.Should().Be(11);
    }

    [Fact(DisplayName = "Event Bingo should keep its login count separate from the normal login missions")]
    public void Test4()
    {
        Given("nine lifetime login days and an event login cell released today, after the day's login");
        var player = WithLoginDays(9);
        var provider = MasterData(EventLogin(Now.AddHours(-1)));

        When("the player refreshes their missions");
        var progress = player.RefreshMissions(provider, Now);

        Then("I expect the event cell to start at zero");
        progress.Single(mission => mission.MasterMissionId == EventLoginId).Progress.Should().Be(0);
    }

    [Fact(DisplayName = "Newbie Bingo should include the current count of a chained normal login mission")]
    public void Test5()
    {
        Given("the 7-day and 14-day normal missions received and the 30-day mission at twenty-one days");
        const long bingoId = 8001050075;
        var player = TestPlayers.With(parts => parts with
        {
            MissionLog = new MissionLog(
            [
                new MissionRecord(NormalLoginId, 8, MissionStatus.Received),
                new MissionRecord(8001010002, 16, MissionStatus.Received),
                new MissionRecord(8001010003, 21, MissionStatus.Progress),
            ],
            [],
            Now),
        });
        var provider = MasterData(
            BingoLogin(bingoId, 30),
            NormalLogin(8001010002, 14, NormalLoginId),
            NormalLogin(8001010003, 30, 8001010002));

        When("the player refreshes the 30-day Bingo sheet");
        var progress = player.RefreshMissions(provider, Now);

        Then("I expect its cell to show twenty-one days");
        progress.Single(mission => mission.MasterMissionId == bingoId).Progress.Should().Be(21);
    }

    [Theory(DisplayName = "Event Bingo should count login days from its release while the player is on an earlier sheet, when ")]
    [InlineData("it was released before the first of three logins", 0, 3)]
    [InlineData("it was released before the last of three logins", 2, 1)]
    [InlineData("it is released after the last login", 3, 0)]
    public void Test6(string _, int releasedAfterDays, int expected)
    {
        Given("an event login cell on the second sheet, and a player on the first");
        var player = WithLoginDays(9);
        var provider = MasterData(EventLogin(Now.AddDays(releasedAfterDays).AddHours(1)) with { Goal = 10 }, sheetIndex: 2);

        Given("the player logs in on three days");
        var sent = Enumerable.Range(1, 3).SelectMany(day => player.RefreshMissions(provider, Now.AddDays(day))).ToList();

        When("the player reaches the second sheet");
        var progress = OnSecondSheet(player).RefreshMissions(provider, Now.AddDays(3).AddMinutes(1));

        Then("I expect the days since its release, and nothing sent about the cell before its sheet came up");
        sent.Should().NotContain(mission => mission.MasterMissionId == EventLoginId);
        progress.Where(mission => mission.MasterMissionId == EventLoginId).Sum(mission => mission.Progress).Should().Be(expected);
    }

    [Fact(DisplayName = "Bingo login cell should be ready to receive when its sheet comes up, if its days are already done")]
    public void Test7()
    {
        Given("a two-day event login cell on the second sheet, and three logins while on the first");
        var player = WithLoginDays(9);
        var provider = MasterData(EventLogin(Now), sheetIndex: 2);
        foreach (var day in Enumerable.Range(1, 3))
        {
            player.RefreshMissions(provider, Now.AddDays(day));
        }

        When("the player reaches the second sheet");
        var progress = OnSecondSheet(player).RefreshMissions(provider, Now.AddDays(3).AddMinutes(1));

        Then("I expect the cell cleared at two of two days");
        progress.Should().Contain(new MissionProgress(EventLoginId, 2, MissionStatus.Clear));
    }

    [Fact(DisplayName = "Bingo login cell should stop counting once it is received")]
    public void Test8()
    {
        Given("a received event login cell on a sheet the player has completed");
        var player = OnSecondSheet(WithLoginDays(9, new MissionRecord(EventLoginId, 2, MissionStatus.Received)));
        var provider = MasterData(EventLogin(Now));

        When("the player logs in the next day");
        player.RefreshMissions(provider, Now.AddDays(1));

        Then("I expect the cell unchanged");
        player.MissionRecords.Should().Contain(new MissionRecord(EventLoginId, 2, MissionStatus.Received));
    }

    private static Player OnSecondSheet(Player player) =>
        TestPlayers.With(parts => parts with
        {
            MissionLog = new MissionLog(player.MissionRecords, [new BingoSheetRecord(FirstSheetId, BingoSheetMasterInfo.LineCount)], player.MissionsSeenAt),
        });

    private static Player WithLoginDays(int days, params MissionRecord[] otherRecords) =>
        TestPlayers.With(parts => parts with
        {
            MissionLog = new MissionLog(
                [new MissionRecord(NormalLoginId, days, MissionStatus.Clear), .. otherRecords],
                [],
                Now),
        });

    private static IMasterDataProvider MasterData(MissionMasterInfo bingo, params MissionMasterInfo[] extraNormalMissions) =>
        MasterData(bingo, 1, extraNormalMissions);

    private static IMasterDataProvider MasterData(MissionMasterInfo bingo, int sheetIndex, params MissionMasterInfo[] extraNormalMissions)
    {
        MissionMasterInfo[] missions =
        [
            NormalLogin(NormalLoginId, 7),
            .. extraNormalMissions,
            bingo,
        ];
        var provider = new Mock<IMasterDataProvider>();
        provider.Setup(data => data.Missions).Returns(missions);
        provider.Setup(data => data.BingoSheets).Returns(
        [
            .. Enumerable.Range(1, 2).Select(index => new BingoSheetMasterInfo(
                FirstSheetId + index - 1,
                9000,
                index,
                [],
                0,
                index == sheetIndex ? [new BingoCellMasterInfo(4, bingo.MasterMissionId)] : [],
                ReleaseWindow.Always)),
        ]);
        provider.Setup(data => data.FindMission(It.IsAny<long>()))
            .Returns((long id) => missions.FirstOrDefault(mission => mission.MasterMissionId == id));
        return provider.Object;
    }

    private static MissionMasterInfo EventLogin(DateTimeOffset releasedAt) =>
        BingoLogin(EventLoginId, 2) with { Release = new ReleaseWindow(releasedAt.UtcDateTime, null, false) };

    private static MissionMasterInfo BingoLogin(long id, int goal) =>
        new(id, MissionMasterInfo.BingoCategory, MissionTypes.LoginCount, 0, goal, "", "", 0, 0, ReleaseWindow.Always);

    private static MissionMasterInfo NormalLogin(long id, int goal, long triggerId = 0) =>
        new(id, MissionMasterInfo.NormalCategory, MissionTypes.LoginCount, triggerId, goal, "", "", 0, 0, ReleaseWindow.Always);
}
