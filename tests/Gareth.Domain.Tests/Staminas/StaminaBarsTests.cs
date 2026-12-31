using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;

namespace Gareth.Domain.Tests.Staminas;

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

    [Theory(DisplayName = "Stamina bars should accept an edit when the amount shown ")]
    [InlineData("has recovered by two since the page loaded", 20)]
    [InlineData("has recovered by one since the page loaded", 21)]
    [InlineData("is still right", 22)]
    public void Test3(string _, int shown)
    {
        Given("a bar stored at 20, ten minutes ago");
        var bars = BarsStoredAt(20, Defaults.UtcNow.AddMinutes(-10));

        When("I set it to 5");
        var isChanged = Edit(bars, shown, 5);

        Then("I expect 5, recovering from now");
        isChanged.Should().BeTrue();
        bars.Normal!.Quantity.Should().Be(5);
        bars.Normal.LastUpdatedAt.Should().Be(Defaults.UtcNow);
    }

    [Theory(DisplayName = "Stamina bars should refuse an edit when the amount shown ")]
    [InlineData("was higher, so some was spent since", 23)]
    [InlineData("was lower than recovery explains, so some was refilled since", 19)]
    public void Test4(string _, int shown)
    {
        Given("a bar stored at 20, ten minutes ago");
        var bars = BarsStoredAt(20, Defaults.UtcNow.AddMinutes(-10));

        When("I set it to 5");
        var edit = () => Edit(bars, shown, 5);

        Then("I expect a conflict and the bar untouched");
        edit.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.AccountBalanceChanged);
        bars.Normal!.Quantity.Should().Be(20);
    }

    private static StaminaBars BarsStoredAt(int quantity, DateTimeOffset at) =>
        new(StaminaGauge.Full(quantity, at), null);

    private bool Edit(StaminaBars bars, int shown, int amount) =>
        bars.Edit(false, new BalanceEdit(shown, amount), 1, GameRegion.Americas, _masterDataProviderMock.Object, Defaults.UtcNow);
}
