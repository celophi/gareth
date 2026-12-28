using System.Text.Json.Nodes;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Quests;

public partial class QuestFinishSpecification
{
    [Fact(DisplayName = "Quest finish should pay the drops rolled at the start once for each defeat, list them, and end the battle in progress")]
    public async Task Test24()
    {
        Given("the battle in progress has a candy drop for enemy 5, and the client reports enemy 5 defeated twice, without the drops, as it does");
        _player = _player! with
        {
            QuestBattle = new()
            {
                MasterQuestChapterId = ChapterId,
                Enemies = [new() { EnemyId = 5, MasterQuestDropIds = [CandyDropId] }],
            },
        };
        _request.Enemies =
        [
            JsonNode.Parse("""{"enemyId":5,"masterEnemyId":1201001,"masterQuestDropGroupId":2017002,"masterQuestDropIds":null,"damage":120,"isRandom":false,"appearCount":2,"defeatCount":2}"""),
            JsonNode.Parse("""{"enemyId":6,"defeatCount":1}"""),
            null,
        ];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the drop listed twice, and two candies beside the clear item");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.DropRewardIds.Should().Equal(CandyDropId, CandyDropId);
        body.Reward.Items.Should().Equal(
            new TestItemViewModel { MasterItemId = 9001, Quantity = 3 },
            new TestItemViewModel { MasterItemId = 1010001, Quantity = 2 });

        Then("I expect the candies saved, the battle in progress gone, and the paid drops remembered");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Items.Single(item => item.MasterId == CandyId).Quantity == 2
                && player.QuestBattle == null
                && player.LastPaidQuestDrops!.MasterQuestChapterId == ChapterId
                && player.LastPaidQuestDrops.MasterQuestDropIds.SequenceEqual(new[] { CandyDropId, CandyDropId }))),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should list the drops of the last finish again, without paying them, when the game sends the same finish again after a lost connection")]
    public async Task Test26()
    {
        Given("no battle in progress, and the last finish of this quest paid two candy drops");
        _player = _player! with
        {
            LastPaidQuestDrops = new() { MasterQuestChapterId = ChapterId, MasterQuestDropIds = [CandyDropId, CandyDropId] },
        };
        _request.Enemies = [JsonNode.Parse("""{"enemyId":5,"defeatCount":2}""")];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the two drops listed, no candy paid, and the drops still remembered");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.DropRewardIds.Should().Equal(CandyDropId, CandyDropId);
        body.Reward.Items.Should().Equal(new TestItemViewModel { MasterItemId = 9001, Quantity = 3 });
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Items.All(item => item.MasterId != CandyId)
                && player.LastPaidQuestDrops!.MasterQuestDropIds.Count == 2)),
            Times.Once());
    }

    [Theory(DisplayName = "Quest finish should list no drops when ")]
    [InlineData("no battle is in progress and no finish was remembered", false, true)]
    [InlineData("the battle is lost", true, false)]
    public async Task Test25(string _, bool battleInProgress, bool isCleared)
    {
        Given("the battle in progress, if any, has a candy drop for enemy 5, and the client reports enemy 5 defeated");
        _player = _player! with
        {
            QuestBattle = battleInProgress
                ? new() { MasterQuestChapterId = ChapterId, Enemies = [new() { EnemyId = 5, MasterQuestDropIds = [CandyDropId] }] }
                : null,
        };
        _request.Enemies = [JsonNode.Parse("""{"enemyId":5,"defeatCount":1}""")];
        _request.IsCleared = isCleared;

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect an empty drop list and no candy");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.DropRewardIds.Should().BeEmpty();
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Items.All(item => item.MasterId != CandyId) && player.QuestBattle == null)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should give a character that an enemy dropped, such as a Knitwit Icon, and send it with the reward")]
    public async Task Test57()
    {
        Given("the battle in progress has a Knitwit Icon drop for enemy 5, and the client reports enemy 5 defeated");
        _player = _player! with
        {
            QuestBattle = new()
            {
                MasterQuestChapterId = ChapterId,
                Enemies = [new() { EnemyId = 5, MasterQuestDropIds = [KnitwitDropId] }],
            },
        };
        _request.Enemies = [JsonNode.Parse("""{"enemyId":5,"defeatCount":1}""")];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the drop listed, and the Knitwit Icon kept and sent");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.DropRewardIds.Should().Equal(KnitwitDropId);
        var reward = (await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>()).Reward;
        reward.Characters
            .Should().Contain(character => character.MasterCharacterId == KnitwitIconId);
        Saved().Characters.Should().Contain(character => character.MasterCharacterId == KnitwitIconId);
    }
}
