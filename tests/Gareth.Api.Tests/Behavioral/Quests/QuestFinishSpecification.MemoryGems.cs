using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Quests;

public partial class QuestFinishSpecification
{
    [Fact(DisplayName = "Quest finish should give the episode's memory gem on the first clear of its last area, and name it for the game's modal")]
    public async Task Test40()
    {
        Given("a chapter that is the last area of an episode with a memory gem");
        _questChapter = _questChapter with { MasterMemoryGemId = 4001110001 };

        When("I clear it for the first time");
        var response = await FinishQuestAsync();

        Then("I expect the gem named, sent in the reward, and kept at level 1");
        var json = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        json.MasterMemoryGemId.Should().Be(4001110001);
        json.Reward.MemoryGems.Single().Should().Be(
            new TestMemoryGemViewModel
            {
                MemoryGemId = "m00000001",
                MasterMemoryGemId = 4001110001,
                Exp = 0,
                Level = 1,
                LimitBreakCount = 0,
                CharacterId = string.Empty,
                IsLocked = false,
                RegisteredAt = Defaults.UtcNow.ToUnixTimeSeconds(),
            });
        Saved().MemoryGems.Should().ContainSingle().Which.MasterMemoryGemId.Should().Be(4001110001);
    }

    [Fact(DisplayName = "Quest finish should not give the episode's memory gem again when the last area was cleared before")]
    public async Task Test41()
    {
        Given("the last area of an episode with a memory gem, cleared before");
        _questChapter = _questChapter with { MasterMemoryGemId = 4001110001 };
        _player = _player! with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 5000 }],
        };

        When("I clear it again");
        var response = await FinishQuestAsync();

        Then("I expect no gem");
        var json = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        json.MasterMemoryGemId.Should().Be(0);
        json.Reward.MemoryGems.Should().BeEmpty();
        Saved().MemoryGems.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should put the episode's memory gem in the gift box, still named, when the gem box is full")]
    public async Task Test44()
    {
        Given("the last area of an episode with a memory gem, and a player whose gem box of 1 is full");
        _questChapter = _questChapter with { MasterMemoryGemId = 4001110001 };
        _masterDataProviderMock
            .Setup(a => a.DefineValueOf("MEMORY_GEM_MAX_POSSESSION_COUNT_DEFAULT"))
            .Returns(1);
        _player = _player! with { MemoryGems = [new MemoryGemDataModel { MemoryGemId = "m00000001", MasterMemoryGemId = 4001000001 }] };

        When("I clear it for the first time");
        var response = await FinishQuestAsync();

        Then("I expect the gem named, no gem kept, and the gem sent as a gift");
        var json = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        json.MasterMemoryGemId.Should().Be(4001110001);
        json.Reward.MemoryGems.Should().BeEmpty();
        var gift = json.Reward.Gifts.Single();
        gift.RewardType.Should().Be((int)RewardType.MemoryGem);
        gift.ItemId.Should().Be(4001110001);

        Then("I expect the gift saved and the gem box unchanged");
        Saved().MemoryGems.Should().ContainSingle();
        Saved().Gifts.Should().ContainSingle().Which.ItemId.Should().Be(4001110001);
    }
}
