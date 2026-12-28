using Gareth.Domain.Gifts;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Gifts;

public class GiftReasonsTests
{
    [Theory(DisplayName = "Gift reasons should name the kind of mission a gift came from, for category ")]
    [InlineData(MissionMasterInfo.NormalCategory, GiftReasons.NormalMission)]
    [InlineData(MissionMasterInfo.DailyCategory, GiftReasons.DailyMission)]
    [InlineData(MissionMasterInfo.EventCategory, GiftReasons.EventMission)]
    [InlineData(MissionMasterInfo.BeginnerCategory, GiftReasons.BeginnerMission)]
    [InlineData(MissionMasterInfo.BingoCategory, GiftReasons.BingoMission)]
    [InlineData(MissionMasterInfo.EventBingoCategory, GiftReasons.BingoMission)]
    [InlineData(0, GiftReasons.NormalMission)]
    public void Test1(int category, long reasonId)
    {
        Given("a mission of the category");
        var mission = new MissionMasterInfo(1, category, 1, 0, 1, string.Empty, string.Empty, 0, 1, ReleaseWindow.Always);

        When("I ask for the reason of its gifts");
        var reason = GiftReasons.OfMission(mission);

        Then("I expect the reason the game names for that kind of mission");
        reason.Should().Be(reasonId);
    }
}
