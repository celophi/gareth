using System.Text.Json.Nodes;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Quests;

public partial class QuestFinishSpecification
{
    private const long AbyssId = 900100000002;
    private const long AbyssRewardId = 350004101001;
    private const long TowerRewardId = 360004000101;
    private const long FloorRewardGroupId = 420035002001;
    private const long SkeinId = 401030101;
    private const long SpellShardId = 401030001;

    [Fact(DisplayName = "Quest finish should end the abyss try, keep the boss's damage and count the allies' uses when an abyss floor is lost")]
    public async Task Test49()
    {
        Given("an abyss run, and a lost abyss floor at the third stage where the game reports 120 damage on the boss and none on the others");
        SetUpAbyss(floor: 4);
        _request.IsCleared = false;
        _request.QuestStage = 3;
        _request.Enemies = [JsonNode.Parse("""{"enemyId":0,"damage":120}"""), JsonNode.Parse("""{"enemyId":1,"damage":0}""")];

        When("I finish it");
        var response = await FinishQuestAsync();

        Then("I expect the run sent with the try over, the damage, the stage, and the avatar's use");
        var abyss = (await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>()).Abyss;
        abyss.Abyss.Should().Be(
            new TestAbyssViewModel
            {
                MasterAbyssId = AbyssId,
                IsChallenging = false,
                IsSectionStarted = true,
                ClearedSectionQuestNumber = 0,
                BossDamage = 120,
                QuestStage = 3,
                MaxMasterQuestChapterId = 0,
                CursorMasterQuestChapterId = 0,
                AbyssStartedAt = Defaults.UtcNowUnixSeconds,
            });
        abyss.AbyssCharacters
            .Select(character => (character.CharacterId, character.UseCount))
            .Should().Equal(("c00000001", 1));
    }

    [Fact(DisplayName = "Quest finish should pay the floor reward and set the checkpoint when an abyss checkpoint floor is cleared for the first time")]
    public async Task Test50()
    {
        Given("an abyss run, and floor 10 with its reward");
        SetUpAbyss(floor: 10);

        When("I clear floor 10");
        var response = await FinishQuestAsync();

        Then("I expect the floor reward listed and paid, and the run at its checkpoint with the allies freed");
        var json = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        json.AbyssClearRewardIds.Should().Equal(AbyssRewardId);
        json.Abyss.Abyss!.CursorMasterQuestChapterId.Should().Be(ChapterId);
        json.Abyss.Abyss.IsSectionStarted.Should().BeFalse();
        json.Abyss.AbyssCharacters.Should().BeEmpty();
        Saved().Points.Should().Contain(point => point.MasterId == SkeinId && point.Quantity == 10);
    }

    [Fact(DisplayName = "Quest finish should pay the tower rewards of the floors a tower quest reaches when it is cleared for the first time")]
    public async Task Test51()
    {
        Given("a tower quest from floor 9 to floor 10, with a reward at floor 10");
        _questChapter = _questChapter with { ChapterNum = 10, ChapterUnlockValue = 1101000 };
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(1101000))
            .Returns(_questChapter with { MasterQuestChapterId = 1101000, ChapterNum = 9 });
        _masterDataProviderMock
            .Setup(a => a.TowerClearRewardsOf(EpisodeId))
            .Returns([new FloorRewardMasterInfo(TowerRewardId, FloorRewardGroupId, 10, ReleaseWindow.Always)]);
        SetUpFloorReward(SpellShardId);

        When("I clear it");
        var response = await FinishQuestAsync();

        Then("I expect the floor reward listed and the spell shards paid");
        var json = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        json.TowerClearRewardIds.Should().Equal(TowerRewardId);
        Saved().Points.Should().Contain(point => point.MasterId == SpellShardId && point.Quantity == 10);
    }

    private void SetUpAbyss(int floor)
    {
        _questChapter = _questChapter with { ChapterNum = floor, ChapterUnlockValue = 1101000 };
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(1101000))
            .Returns(_questChapter with { MasterQuestChapterId = 1101000, ChapterNum = floor - 2 });
        _masterDataProviderMock
            .Setup(a => a.AbyssOfEpisode(EpisodeId))
            .Returns(new AbyssMasterInfo(AbyssId, EpisodeId, 100, 10, 2, 5, 2, ReleaseWindow.Always));
        _masterDataProviderMock
            .Setup(a => a.AbyssClearRewardsOf(EpisodeId))
            .Returns([new FloorRewardMasterInfo(AbyssRewardId, FloorRewardGroupId, 10, ReleaseWindow.Always)]);
        SetUpFloorReward(SkeinId);
        _player = _player! with
        {
            Abysses =
            [
                new AbyssDataModel
                {
                    MasterAbyssId = AbyssId,
                    IsChallenging = true,
                    IsSectionStarted = true,
                    QuestStage = 1,
                    StartedAt = Defaults.UtcNowUnixSeconds,
                    ChallengeCount = 1,
                    LastChallengedAt = Defaults.UtcNowUnixSeconds,
                },
            ],
        };
    }

    private void SetUpFloorReward(long pointId) =>
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(FloorRewardGroupId))
            .Returns([new QuestRewardMasterInfo(7201, FloorRewardGroupId, RewardType.Point, pointId, 10)]);
}
