using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Missions;

public class PlayerBingoLoginTests
{
    private const long NormalLoginId = 8001010001;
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
        Given("nine lifetime login days and a new event Bingo login cell");
        const long bingoId = 8001051170;
        var player = WithLoginDays(9);
        var provider = MasterData(BingoLogin(bingoId, 2, MissionMasterInfo.EventBingoCategory));

        When("the player refreshes their missions");
        var progress = player.RefreshMissions(provider, Now);

        Then("I expect the event cell to start at zero");
        progress.Single(mission => mission.MasterMissionId == bingoId).Progress.Should().Be(0);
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

    private static Player WithLoginDays(int days, params MissionRecord[] otherRecords) =>
        TestPlayers.With(parts => parts with
        {
            MissionLog = new MissionLog(
                [new MissionRecord(NormalLoginId, days, MissionStatus.Clear), .. otherRecords],
                [],
                Now),
        });

    private static IMasterDataProvider MasterData(MissionMasterInfo bingo, params MissionMasterInfo[] extraNormalMissions)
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
            new BingoSheetMasterInfo(9001, 9000, 1, [], 0, [new BingoCellMasterInfo(4, bingo.MasterMissionId)], ReleaseWindow.Always),
        ]);
        provider.Setup(data => data.FindMission(It.IsAny<long>()))
            .Returns((long id) => missions.FirstOrDefault(mission => mission.MasterMissionId == id));
        return provider.Object;
    }

    private static MissionMasterInfo BingoLogin(long id, int goal, int category = MissionMasterInfo.BingoCategory) =>
        new(id, category, MissionTypes.LoginCount, 0, goal, "", "", 0, 0, ReleaseWindow.Always);

    private static MissionMasterInfo NormalLogin(long id, int goal, long triggerId = 0) =>
        new(id, MissionMasterInfo.NormalCategory, MissionTypes.LoginCount, triggerId, goal, "", "", 0, 0, ReleaseWindow.Always);
}
