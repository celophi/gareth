using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Domain.Characters;
using Gareth.Domain.Missions;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Quests;

public partial class QuestFinishSpecification
{
    [Fact(DisplayName = "Quest finish should achieve every mission of a fast clear with no knock-outs, the complete mission too, and pay their gems")]
    public async Task Test34()
    {
        Given("the chapter's S rank, no knock-out and one knock-out missions, and a player with 1000 gems");
        UseStoryMissions();
        _player = _player! with { Gems = 1000 };
        _request.ClearTime = 40;
        _request.Characters = [CharacterLog(0), CharacterLog(0)];

        When("I clear the quest in 40 seconds with no knock-outs");
        var response = await FinishQuestAsync();

        Then("I expect all four missions sent as new and in the chapter");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.ClearQuestMissionIds
            .Should().Equal(CompleteMissionId, RankSMissionId, NoKnockOutMissionId, OneKnockOutMissionId);
        body.QuestChapter.ClearedMasterQuestMissionIds
            .Should().BeEquivalentTo([CompleteMissionId, RankSMissionId, NoKnockOutMissionId, OneKnockOutMissionId]);

        Then("I expect 50 first clear gems, 3 x 10 and 30 more, saved with the missions");
        Saved().Gems.Should().Be(1110);
        Saved().QuestChapters.Single().ClearedMissionIds
            .Should().BeEquivalentTo([CompleteMissionId, RankSMissionId, NoKnockOutMissionId, OneKnockOutMissionId]);
    }

    [Fact(DisplayName = "Quest finish should achieve only the missions a slow clear with one knock-out meets")]
    public async Task Test35()
    {
        Given("the chapter's S rank, no knock-out and one knock-out missions");
        UseStoryMissions();
        _request.ClearTime = 41;
        _request.Characters = [CharacterLog(1), null, CharacterLog(0)];

        When("I clear the quest in 41 seconds with one knock-out");
        var response = await FinishQuestAsync();

        Then("I expect only the one knock-out mission");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.ClearQuestMissionIds.Should().Equal(OneKnockOutMissionId);
        Saved().QuestChapters.Single().ClearedMissionIds.Should().Equal(OneKnockOutMissionId);
    }

    [Fact(DisplayName = "Quest finish should pay only the missions achieved for the first time")]
    public async Task Test36()
    {
        Given("a player who achieved the one knock-out mission before, with 1000 gems");
        UseStoryMissions();
        _player = _player! with
        {
            Gems = 1000,
            QuestChapters =
            [
                new QuestChapterDataModel
                {
                    MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 70,
                    ClearedMissionIds = [OneKnockOutMissionId],
                },
            ],
        };
        _request.ClearTime = 30;

        When("I clear the quest again in 30 seconds with no knock-outs");
        var response = await FinishQuestAsync();

        Then("I expect the other three as new, and 10 + 10 + 30 gems");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.ClearQuestMissionIds.Should().Equal(CompleteMissionId, RankSMissionId, NoKnockOutMissionId);
        Saved().Gems.Should().Be(1050);
        Saved().QuestChapters.Single().ClearedMissionIds
            .Should().BeEquivalentTo([OneKnockOutMissionId, CompleteMissionId, RankSMissionId, NoKnockOutMissionId]);
    }

    [Fact(DisplayName = "Quest finish should achieve no mission when the quest is lost")]
    public async Task Test37()
    {
        Given("the chapter's missions");
        UseStoryMissions();
        _request.IsCleared = false;
        _request.ClearTime = 10;

        When("I lose the quest");
        var response = await FinishQuestAsync();

        Then("I expect no mission");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.ClearQuestMissionIds.Should().BeEmpty();
        Saved().QuestChapters.Single().ClearedMissionIds.Should().BeEmpty();
    }

    [Theory(DisplayName = "Quest finish should judge a mission by ")]
    [InlineData("the no-continue rule, met when the battle was not continued", 3, 0, 999, true)]
    [InlineData("an A rank, met at the A time", 1, 3, 60, true)]
    [InlineData("a B rank, not met past the B time", 1, 2, 81, false)]
    [InlineData("a type the server does not judge", 7, 0, 1, false)]
    public async Task Test38(string _, int missionType, int requiredValue, int clearTime, bool isAchieved)
    {
        Given("a chapter with that one mission");
        _missions = [new(RankSMissionId, missionType, requiredValue, MissionRewardGroupId)];
        _request.ClearTime = clearTime;

        When("I clear the quest");
        var response = await FinishQuestAsync();

        Then("I expect the mission achieved only when its rule is met");
        var ids = (await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>()).ClearQuestMissionIds;
        (ids.Count == 1).Should().Be(isAchieved);
    }

    [Fact(DisplayName = "Quest finish should not achieve the no-continue mission when the battle was continued")]
    public async Task Test39()
    {
        Given("a chapter whose one mission is to clear without continuing, and a battle continued once");
        _missions = [new(RankSMissionId, 3, 0, MissionRewardGroupId)];
        _player = _player! with { QuestBattle = new QuestBattleDataModel { MasterQuestChapterId = ChapterId, ContinueCount = 1 } };

        When("I clear the quest");
        var response = await FinishQuestAsync();

        Then("I expect no mission achieved and the battle ended");
        (await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>()).ClearQuestMissionIds.Should().BeEmpty();
        Saved().QuestBattle.Should().BeNull();
    }

    [Fact(DisplayName = "Quest finish should count the clear toward the quest clear missions and send their new progress")]
    public async Task Test42()
    {
        Given("missions for clearing quests, and a training chapter");
        _masterDataProviderMock.SetUpMissionList();
        _questChapter = _questChapter with { EpisodeType = 2 };

        When("I clear it");
        var response = await FinishQuestAsync();

        Then("I expect the daily clear and daily training missions cleared, and a bingo cell one clear further");
        var json = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        json.Missions.Should().Contain(
        [
            new TestMissionViewModel { MasterMissionId = TestMissionMasterData.DailyQuestClearId, Progress = 1, Status = 2 },
            new TestMissionViewModel { MasterMissionId = TestMissionMasterData.DailyEpisodeClearId, Progress = 1, Status = 2 },
            new TestMissionViewModel { MasterMissionId = TestMissionMasterData.FirstCellMissionId, Progress = 1, Status = 1 },
        ]);
        Saved().Missions.Should().Contain(mission => mission.MasterMissionId == TestMissionMasterData.DailyQuestClearId && mission.Count == 1);
    }

    [Fact(DisplayName = "Quest finish should not count a quest that was not cleared")]
    public async Task Test43()
    {
        Given("missions for clearing quests");
        _masterDataProviderMock.SetUpMissionList();

        When("I finish the quest without clearing it");
        _request.IsCleared = false;
        var response = await FinishQuestAsync();

        Then("I expect no quest clear mission sent");
        var json = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        json.Missions
            .Select(mission => mission.MasterMissionId)
            .Should().NotContain(TestMissionMasterData.DailyQuestClearId);
    }

    [Fact(DisplayName = "Quest finish should count skills and special attacks toward the battle missions, and keep a better combo")]
    public async Task Test46()
    {
        Given("battle missions, a best combo of 60 so far, and a battle with 5 skills, 4 special attacks and a 120-hit combo");
        _masterDataProviderMock.SetUpMissionList();
        _player = _player! with { Missions = [TestMissionMasterData.Record(TestMissionMasterData.MaxComboMissionId, 60, MissionStatus.Progress)] };
        _request.Skills = [SkillLog(3), SkillLog(2)];
        _request.SpecialAttacks = [SkillLog(4)];
        _request.ComboMaxCount = 120;

        When("I clear it");
        var response = await FinishQuestAsync();

        Then("I expect the skill and special attack missions counted, and the combo mission cleared, shown at its goal");
        var json = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        json.Missions.Should().Contain(
        [
            new TestMissionViewModel { MasterMissionId = TestMissionMasterData.SkillMissionId, Progress = 5, Status = 1 },
            new TestMissionViewModel { MasterMissionId = TestMissionMasterData.SpecialAttackMissionId, Progress = 4, Status = 1 },
            new TestMissionViewModel { MasterMissionId = TestMissionMasterData.MaxComboMissionId, Progress = 100, Status = 2 },
        ]);
        Saved().Missions.Should().Contain(mission => mission.MasterMissionId == TestMissionMasterData.MaxComboMissionId && mission.Count == 120);
    }

    [Fact(DisplayName = "Quest finish should keep the best combo when a battle's combo is lower")]
    public async Task Test47()
    {
        Given("a best combo of 60 so far, and a battle with a 40-hit combo");
        _masterDataProviderMock.SetUpMissionList();
        _player = _player! with { Missions = [TestMissionMasterData.Record(TestMissionMasterData.MaxComboMissionId, 60, MissionStatus.Progress)] };
        _request.ComboMaxCount = 40;

        When("I clear it");
        var response = await FinishQuestAsync();

        Then("I expect the combo mission not sent, and still at 60");
        var json = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        json.Missions
            .Select(mission => mission.MasterMissionId)
            .Should().NotContain(TestMissionMasterData.MaxComboMissionId);
        Saved().Missions.Should().Contain(mission => mission.MasterMissionId == TestMissionMasterData.MaxComboMissionId && mission.Count == 60);
    }

    [Fact(DisplayName = "Quest finish should count a lost battle's special attacks")]
    public async Task Test48()
    {
        Given("battle missions, and a lost battle with 2 special attacks");
        _masterDataProviderMock.SetUpMissionList();
        _request.IsCleared = false;
        _request.SpecialAttacks = [SkillLog(2)];

        When("I finish it");
        var response = await FinishQuestAsync();

        Then("I expect the special attack mission at 2");
        var json = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        json.Missions.Should().Contain(
            new TestMissionViewModel { MasterMissionId = TestMissionMasterData.SpecialAttackMissionId, Progress = 2, Status = 1 });
    }

    [Theory(DisplayName = "Quest finish should judge a battle mission by ")]
    [InlineData("the best combo, met at the combo asked for", 2, 10, 10, 0, 0, 0, true)]
    [InlineData("the best combo, not met one short", 2, 10, 9, 0, 0, 0, false)]
    [InlineData("the special attacks, met at the count asked for", 5, 2, 0, 2, 0, 0, true)]
    [InlineData("the special attacks, not met one short", 5, 2, 0, 1, 0, 0, false)]
    [InlineData("the element attacks, met at the count asked for", 6, 2, 0, 0, 2, 0, true)]
    [InlineData("the element attacks, not met one short", 6, 2, 0, 0, 1, 0, false)]
    [InlineData("using no items, met when none was used", 13, 0, 0, 0, 0, 0, true)]
    [InlineData("using no items, not met when one was used", 13, 0, 0, 0, 0, 1, false)]
    public async Task Test72(
        string _, int missionType, int requiredValue, int combo, int specialAttacks, int elementAttacks, int itemsUsed, bool isAchieved)
    {
        Given("a chapter with that one mission, and a battle with those numbers");
        _missions = [new(RankSMissionId, missionType, requiredValue, MissionRewardGroupId)];
        _player = _player! with { Items = [new() { MasterId = CandyId, Quantity = 5 }] };
        _request.ComboMaxCount = combo;
        _request.SpecialAttacks = [SkillLog(specialAttacks)];
        _request.ElementAttacks = [SkillLog(elementAttacks)];
        _request.ConsumeBattleItems = [new(CandyId, itemsUsed)];

        When("I clear the quest");
        var response = await FinishQuestAsync();

        Then("I expect the mission achieved only when its rule is met");
        var ids = (await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>()).ClearQuestMissionIds;
        (ids.Count == 1).Should().Be(isAchieved);
    }

    [Theory(DisplayName = "Quest finish should count each repeated clear toward the missions that ask for several ")]
    [InlineData("clears of the chapter", MissionTypes.QuestChapterClear, "")]
    [InlineData("S-rank clears of the chapter", MissionTypes.QuestChapterClearTimeRank, "4")]
    public async Task Test74(string _, int missionType, string conditionB)
    {
        Given("a mission for this chapter at 2, and a chapter cleared twice at S rank");
        UseMissionAfterTwoClears(missionType, conditionB);
        _request.ClearTime = 40;

        When("I clear the chapter at S rank again");
        var response = await FinishQuestAsync();

        Then("I expect the mission sent and saved at 3");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Missions.ShouldReportCountedMission(3);
        Saved().Missions.Should().Contain(mission => mission.MasterMissionId == TestMissionMasterData.CountedMissionId && mission.Count == 3);
    }

    [Theory(DisplayName = "Quest finish should not count a lost battle toward the missions that ask for several ")]
    [InlineData("clears of the chapter", MissionTypes.QuestChapterClear, "")]
    [InlineData("S-rank clears of the chapter", MissionTypes.QuestChapterClearTimeRank, "4")]
    public async Task Test75(string _, int missionType, string conditionB)
    {
        Given("a mission for this chapter at 2, and a chapter cleared twice at S rank");
        UseMissionAfterTwoClears(missionType, conditionB);
        _request.IsCleared = false;
        _request.ClearTime = 40;

        When("I lose the chapter");
        var response = await FinishQuestAsync();

        Then("I expect the mission not sent, and still at 2");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Missions
            .Select(mission => mission.MasterMissionId)
            .Should().NotContain(TestMissionMasterData.CountedMissionId);
        Saved().Missions.Should().Contain(mission => mission.MasterMissionId == TestMissionMasterData.CountedMissionId && mission.Count == 2);
    }

    [Theory(DisplayName = "Quest finish should measure a mission to clear the chapter solo by the clears that were not in co-op, when the two before were ")]
    [InlineData("both solo, or saved before co-op clears were told apart", 0, 3)]
    [InlineData("one solo and one in co-op", 1, 2)]
    [InlineData("both in co-op", 2, 1)]
    public async Task Test76(string _, int coopClearCount, int expectedProgress)
    {
        Given("a mission to clear this chapter solo, and a chapter cleared twice");
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.QuestChapterClearSinglePlay, "1101001");
        _player = _player! with
        {
            QuestChapters =
            [
                new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 2, ClearCount = 2, CoopClearCount = coopClearCount, ClearTime = 40 },
            ],
        };

        When("I clear the chapter solo");
        var response = await FinishQuestAsync();

        Then("I expect the solo clears counted, this one too");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Missions.ShouldReportCountedMission(expectedProgress);

        Then("I expect the chapter's third clear saved, with no more in co-op than before");
        Saved().QuestChapters.Single().ClearCount.Should().Be(3);
        Saved().QuestChapters.Single().CoopClearCount.Should().Be(coopClearCount);
    }

    [Theory(DisplayName = "Quest finish should move a mission that is one short of its goal to ")]
    [InlineData("cleared, when it asks for S-rank clears of any quest and the clear is an S rank", MissionTypes.QuestClearTimeRank, "4", 40, "", 100, MissionStatus.Clear)]
    [InlineData("nothing new, when it asks for S-rank clears of any quest and the clear is an A rank", MissionTypes.QuestClearTimeRank, "4", 41, "", 99, MissionStatus.Progress)]
    [InlineData("cleared, when it asks for clears with a memory gem and a party member wears one", MissionTypes.QuestClearMemoryGem, "", 40, StarterRoster.AvatarCharacterId, 100, MissionStatus.Clear)]
    [InlineData("nothing new, when it asks for clears with a memory gem and nobody wears one", MissionTypes.QuestClearMemoryGem, "", 40, "", 99, MissionStatus.Progress)]
    public async Task Test77(
        string _, int missionType, string conditionA, int clearTime, string memoryGemWornBy, int expectedCount, MissionStatus expectedStatus)
    {
        Given("a mission at 99 of 100, and a player with one memory gem");
        _masterDataProviderMock.SetUpCountedMission(missionType, conditionA);
        _player = _player! with
        {
            MemoryGems = [new MemoryGemDataModel { MemoryGemId = "m00000001", MasterMemoryGemId = 4001110001, CharacterId = memoryGemWornBy }],
            Missions = [TestMissionMasterData.Record(TestMissionMasterData.CountedMissionId, 99, MissionStatus.Progress)],
        };
        _request.ClearTime = clearTime;

        When("I clear the quest");
        await FinishQuestAsync();

        Then("I expect the mission saved at that count and status");
        Saved().Missions.Should().Contain(TestMissionMasterData.Record(TestMissionMasterData.CountedMissionId, expectedCount, expectedStatus));
    }

    private void UseMissionAfterTwoClears(int missionType, string conditionB)
    {
        _masterDataProviderMock.SetUpCountedMission(missionType, "1101001", conditionB);
        _player = _player! with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 2, ClearCount = 2, ClearTime = 40 }],
            Missions = [TestMissionMasterData.Record(TestMissionMasterData.CountedMissionId, 2, MissionStatus.Progress)],
        };
    }
}
