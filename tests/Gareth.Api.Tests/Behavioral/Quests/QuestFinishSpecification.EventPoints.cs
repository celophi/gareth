using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Quests;

public partial class QuestFinishSpecification
{
    private const long EventPointId = 401020047;
    private const long AvatarMasterCharacterId = 600211101001;

    [Theory(DisplayName = "Quest finish should send the clear rank, and pay the event point bonus of the rank and of bonus characters, when ")]
    [InlineData("the avatar is a bonus character at its limit break, and the rank is new", 0, 30, 75, 255)]
    [InlineData("the bonus is for another limit break", 1, 30, 0, 180)]
    public async Task Test58(string _, int bonusLimitBreak, int rankBonus, int characterBonus, int paid)
    {
        Given("an event chapter paying 150 event points, rank S worth 20% at 40 seconds, and a 50% bonus for the avatar");
        _questChapter = _questChapter with { EventPointId = EventPointId, HardEventPointId = EventPointId + 1 };
        _clearRewards = [new(5003, ClearRewardGroupId, RewardType.Point, EventPointId, 150)];
        _request.ClearTime = 30;
        _masterDataProviderMock
            .Setup(a => a.FindQuestTimeRank(TimeRankId))
            .Returns(new QuestTimeRankMasterInfo(TimeRankId, 40, 60, 80, RankSBonusRate: 2000, RankABonusRate: 1000));
        _masterDataProviderMock
            .Setup(a => a.QuestBonusesOf(EpisodeId))
            .Returns([new QuestBonusMasterInfo(AvatarMasterCharacterId, bonusLimitBreak, 15000)]);
        _masterDataProviderMock.Setup(a => a.DefineValueOf(Defines.EventPointBonusMaxCharacters)).Returns(9);

        When("I clear the quest with the starter party, the avatar alone, in 30 seconds");
        var response = await FinishQuestAsync();

        Then("I expect rank S, new, the two bonuses, and the event points with both bonuses");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.ClearTimeRank.Should().Be(QuestTimeRankMasterInfo.RankS);
        body.IsClearTimeRankUp.Should().BeTrue();
        body.BonusNormalEventPoint.Should().Be(rankBonus);
        body.SpecialBonusNormalEventPoint.Should().Be(characterBonus);
        body.BonusHardEventPoint.Should().Be(0);
        body.Reward.Points.Should().Contain(new TestPointViewModel { MasterPointId = EventPointId, Quantity = paid });
        Saved().Points.Should().ContainSingle(point => point.MasterId == EventPointId).Which.Quantity.Should().Be(paid);
    }

    [Fact(DisplayName = "Quest finish should not mark the clear rank as new when an earlier clear was as fast")]
    public async Task Test59()
    {
        Given("the chapter was cleared before in 35 seconds, also rank S");
        _player = _player! with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 35 }],
        };
        _request.ClearTime = 30;

        When("I clear it again in 30 seconds");
        var response = await FinishQuestAsync();

        Then("I expect rank S, not new");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.ClearTimeRank.Should().Be(QuestTimeRankMasterInfo.RankS);
        body.IsClearTimeRankUp.Should().BeFalse();
    }
}
