using Gareth.Api.Tests.Common;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;

namespace Gareth.Api.Tests.Unit.Domain;

public class StaminaBarsTests
{
    private const long ChapterId = 210010001105;
    private const long EpisodeId = 2100100011;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private readonly QuestChapterMasterInfo _chapter = new(ChapterId, EpisodeId, 10, 0, 0, 0, 0, 0, 0, 0);
    private IReadOnlyList<QuestCampaignMasterInfo> _campaigns = [];

    public StaminaBarsTests()
    {
        _masterDataProviderMock
            .Setup(a => a.QuestCampaignsOf(ChapterId, EpisodeId))
            .Returns(() => _campaigns);
    }

    [Fact(DisplayName = "Stamina bars should take the chapter's cost from the normal bar")]
    public void Test1()
    {
        Given("full bars and a chapter costing 10");
        var bars = StaminaBars.Full;

        When("I charge the chapter");
        bars.Charge(_chapter, 1, GameRegion.Americas, _masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect 40 of the starting 50 left, and the event bar untouched");
        bars.Normal!.Quantity.Should().Be(StaminaBars.StarterStamina - 10);
        bars.Event.Should().BeNull();
    }

    [Fact(DisplayName = "Stamina bars should charge nothing when a campaign makes the chapter free")]
    public void Test2()
    {
        Given("full bars and a running campaign that takes the cost to 0");
        var bars = StaminaBars.Full;
        _campaigns = [new QuestCampaignMasterInfo(EpisodeId, ChapterId, 0, ReleaseWindow.Always)];

        When("I charge the chapter");
        bars.Charge(_chapter, 1, GameRegion.Americas, _masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect the bars untouched");
        bars.Normal.Should().BeNull();
    }

    [Fact(DisplayName = "Stamina bars should refuse a chapter that costs more than they hold and keep what they hold")]
    public void Test3()
    {
        Given("a normal bar holding 4");
        var gauge = new StaminaGauge(4, Defaults.UtcNow);
        var bars = new StaminaBars(gauge, null);

        When("I charge a chapter costing 10");
        var charge = () => bars.Charge(_chapter, 1, GameRegion.Americas, _masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect StaminaInsufficient and the bar kept at 4");
        charge.Should().Throw<GameException>().Which.Should().BeEquivalentTo(new
        {
            ErrorType = GameErrorType.StaminaInsufficient,
            Details = $"Chapter {ChapterId} costs 10 stamina; the player has 4.",
        });
        bars.Normal.Should().Be(gauge);
    }
}
