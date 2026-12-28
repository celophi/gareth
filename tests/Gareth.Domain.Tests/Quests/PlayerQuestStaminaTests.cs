using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Quests;

public class PlayerQuestStaminaTests
{
    private const long ChapterId = 210010000105;

    private readonly Player _player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private readonly Mock<IRandomProvider> _randomProviderMock = new();

    public PlayerQuestStaminaTests()
    {
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns((long chapterId) => new QuestChapterMasterInfo(chapterId, 1, 5, 0, 0, 100, 0, 0, 0, 0));
        _masterDataProviderMock
            .Setup(a => a.QuestCampaignsOf(It.IsAny<long>(), It.IsAny<long>()))
            .Returns(Array.Empty<QuestCampaignMasterInfo>());
        _masterDataProviderMock
            .Setup(a => a.MaxStaminaOf(It.IsAny<int>(), It.IsAny<bool>()))
            .Returns(20);
    }

    [Theory(DisplayName = "Player should ")]
    [InlineData("charge a quest's stamina when charging is on", true, false, 15)]
    [InlineData("charge nothing when charging is off", false, false, 20)]
    [InlineData("charge nothing for a retry", true, true, 20)]
    public void Test1(string _, bool chargesStamina, bool isRetry, int staminaLeft)
    {
        Given("a player with full stamina of 20 and a quest that costs 5");
        var masterDataProvider = _masterDataProviderMock.Object;

        When("I start the quest");
        _player.StartQuest(new QuestStart(ChapterId, [], isRetry), masterDataProvider, _randomProviderMock.Object, chargesStamina, Defaults.UtcNow);

        Then("I expect the stamina left");
        _player.StatusAt(Defaults.UtcNow, masterDataProvider).Stamina.Quantity.Should().Be(staminaLeft);
    }
}
