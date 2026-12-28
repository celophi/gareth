using System.Globalization;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Missions;

public class PlayerQuestClearMissionTests
{
    private const long ChapterId = 210031007103;
    private const long OtherChapterId = 210031007104;
    private const long MissionId = 8001033233;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    public PlayerQuestClearMissionTests()
    {
        var mission = new MissionMasterInfo(
            MissionId, MissionMasterInfo.EventCategory, MissionTypes.QuestChapterClear, 0, 5,
            ChapterId.ToString(CultureInfo.InvariantCulture), "", 0, 1, ReleaseWindow.Always);
        _masterDataProviderMock.Setup(a => a.Missions).Returns([mission]);
        _masterDataProviderMock.Setup(a => a.FindMission(MissionId)).Returns(mission);
    }

    [Theory(DisplayName = "Player should measure a mission for five clears of a chapter by the clears it has, at ")]
    [InlineData("none", 0, 0, MissionStatus.Progress)]
    [InlineData("four", 4, 4, MissionStatus.Progress)]
    [InlineData("five", 5, 5, MissionStatus.Clear)]
    [InlineData("six, shown as five", 6, 5, MissionStatus.Clear)]
    public void Test1(string _, int clearCount, int progress, MissionStatus status)
    {
        Given("a chapter cleared that many times out of ten plays");
        var player = WithClears(ChapterId, clearCount);

        When("the player gets their missions");
        var missions = player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the mission at that many clears, and cleared from five on");
        missions.Should().Equal(new MissionProgress(MissionId, progress, status));
    }

    [Fact(DisplayName = "Player should not measure a chapter clear mission by the clears of another chapter")]
    public void Test2()
    {
        Given("another chapter cleared five times");
        var player = WithClears(OtherChapterId, 5);

        When("the player gets their missions");
        var missions = player.RefreshMissions(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the mission still at none");
        missions.Should().Equal(new MissionProgress(MissionId, 0, MissionStatus.Progress));
    }

    private static Player WithClears(long chapterId, int clearCount) => TestPlayers.With(parts => parts with
    {
        QuestLog = new QuestLog([new QuestChapterRecord(chapterId, 10, clearCount, 40)], null, null),
    });
}
