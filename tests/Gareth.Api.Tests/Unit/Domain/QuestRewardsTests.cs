using Gareth.Api.Tests.Common;
using Gareth.Domain.Providers;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Domain;

public class QuestRewardsTests
{
    private const long EpisodeId = 200000041010;
    private const long PreviousChapterId = 210041010108;
    private const long ChapterId = 210041010110;
    private const long FirstClearGroupId = 410000000001;
    private const long ClearGroupId = 410000000002;
    private const long ChestGroupId = 410000000003;
    private const long DropGroupId = 410000000004;
    private const long TowerGroupId = 420035001003;
    private const long AbyssGroupId = 420035002001;
    private const long TowerRewardId = 330004000110;
    private const long AbyssRewardId = 350004101001;

    private static readonly DateTimeOffset Now = Defaults.RegisteredAt;

    private static readonly QuestChapterMasterInfo Chapter =
        new(ChapterId, EpisodeId, 0, 0, 0, 0, FirstClearGroupId, ClearGroupId, 0, 0) { ChapterNum = 10, ChapterUnlockValue = PreviousChapterId };

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };

    public QuestRewardsTests()
    {
        _masterDataProviderMock.Setup(provider => provider.GetQuestChapter(PreviousChapterId))
            .Returns(new QuestChapterMasterInfo(PreviousChapterId, EpisodeId, 0, 0, 0, 0, 0, 0, 0, 0) { ChapterNum = 8 });
        _masterDataProviderMock.Setup(provider => provider.TowerClearRewardsOf(EpisodeId))
            .Returns([new FloorRewardMasterInfo(TowerRewardId, TowerGroupId, 10, ReleaseWindow.Always)]);
        _masterDataProviderMock.Setup(provider => provider.AbyssClearRewardsOf(EpisodeId))
            .Returns([new FloorRewardMasterInfo(AbyssRewardId, AbyssGroupId, 10, ReleaseWindow.Always)]);
        _masterDataProviderMock.Setup(provider => provider.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => [new QuestRewardMasterInfo(groupId + 1, groupId, QuestRewardMasterInfo.ItemRewardType, 1, 1)]);
    }

    [Fact(DisplayName = "Quest rewards should list every reward in a fixed order when a quest is cleared for the first time")]
    public void Test1()
    {
        When("I work out the rewards of a first clear of an abyss floor with a chest and a drop");
        var rewards = RewardsOf(isCleared: true, isFirstCleared: true, isAbyss: true);

        Then("I expect the clear reward, then the first clear, the chest, the drop, the tower floor and the abyss floor");
        rewards.All.Select(reward => reward.MasterRewardGroupId)
            .Should().Equal(ClearGroupId, FirstClearGroupId, ChestGroupId, DropGroupId, TowerGroupId, AbyssGroupId);
        rewards.Clear.Select(reward => reward.MasterRewardGroupId).Should().Equal(ClearGroupId);
        rewards.TowerFloors.Select(floor => floor.Id).Should().Equal(TowerRewardId);
        rewards.AbyssFloors.Select(floor => floor.Id).Should().Equal(AbyssRewardId);
    }

    [Fact(DisplayName = "Quest rewards should pay no first clear or floor rewards when the quest was cleared before")]
    public void Test2()
    {
        When("I work out the rewards of a repeat clear");
        var rewards = RewardsOf(isCleared: true, isFirstCleared: false, isAbyss: true);

        Then("I expect the clear reward and what was found, and no floor reward table read");
        rewards.All.Select(reward => reward.MasterRewardGroupId).Should().Equal(ClearGroupId, ChestGroupId, DropGroupId);
        rewards.TowerFloors.Should().BeEmpty();
        rewards.AbyssFloors.Should().BeEmpty();
        _masterDataProviderMock.Verify(provider => provider.TowerClearRewardsOf(It.IsAny<long>()), Times.Never);
    }

    [Fact(DisplayName = "Quest rewards should pay only what was found when the quest is lost")]
    public void Test3()
    {
        When("I work out the rewards of a lost quest");
        var rewards = RewardsOf(isCleared: false, isFirstCleared: false, isAbyss: false);

        Then("I expect no clear reward, only the chest and the drop");
        rewards.Clear.Should().BeEmpty();
        rewards.All.Select(reward => reward.MasterRewardGroupId).Should().Equal(ChestGroupId, DropGroupId);
    }

    [Fact(DisplayName = "Quest rewards should pay no abyss floor when the quest is not in an abyss")]
    public void Test4()
    {
        When("I work out the rewards of a first clear outside an abyss");
        var rewards = RewardsOf(isCleared: true, isFirstCleared: true, isAbyss: false);

        Then("I expect the tower floor but no abyss floor");
        rewards.TowerFloors.Select(floor => floor.Id).Should().Equal(TowerRewardId);
        rewards.AbyssFloors.Should().BeEmpty();
        _masterDataProviderMock.Verify(provider => provider.AbyssClearRewardsOf(It.IsAny<long>()), Times.Never);
    }

    #region Helpers

    private QuestRewards RewardsOf(bool isCleared, bool isFirstCleared, bool isAbyss) =>
        QuestRewards.Of(
            Chapter, isCleared, isFirstCleared, isAbyss, [ChestGroupId, DropGroupId], _masterDataProviderMock.Object, Now, GameRegion.Americas);

    #endregion
}
