using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Quests;

public partial class QuestFinishSpecification
{
    [Fact(DisplayName = "Quest finish should give the content of a treasure chest and remember it as opened when the player opens it for the first time")]
    public async Task Test18()
    {
        Given("the player opened the chest with candy");
        _request.MasterTreasureChestIds = [CandyChestId];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the candy beside the clear item, and the chest as opened");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.Items.Should().Equal(
            new TestItemViewModel { MasterItemId = 9001, Quantity = 3 },
            new TestItemViewModel { MasterItemId = 1010001, Quantity = 2 });
        body.QuestChapter.MasterTreasureChestIds.Should().Equal(CandyChestId);

        Then("I expect both to have been saved");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Items.Single(item => item.MasterId == CandyId).Quantity == 2
                && player.QuestChapters.Single().TreasureChestIds.Single() == CandyChestId)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should send a treasure chest's content that the game data marks as a gift to the gift box")]
    public async Task Test73()
    {
        Given("a player with 1000 gems who opens the chest whose 200 gems are a gift");
        _player = _player! with { Gems = 1000 };
        _request.MasterTreasureChestIds = [GiftChestId];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect one gift of 200 gems from a scout quest treasure box, and only the first clear's gems on the player");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        var gift = body.Reward.Gifts.Should().ContainSingle().Subject;
        gift.ItemCount.Should().Be(200);
        gift.MasterReasonId.Should().Be(430000150000);
        body.QuestChapter.MasterTreasureChestIds.Should().Equal(GiftChestId);
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Gems == 1050 && player.Gifts.Count == 1)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should add the gems of a first clear and a treasure chest to the player's gems and send the new balance")]
    public async Task Test27()
    {
        Given("a player with 1000 gems who opens the chest with 100 gems on a first clear worth 50");
        _player = _player! with { Gems = 1000 };
        _request.MasterTreasureChestIds = [GemChestId];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect one entry with the new balance, as the client sets its gems to it");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.Gems.Should().Equal(new TestGemViewModel { ChargeAmount = 0, FreeAmount = 1150 });
        body.QuestChapter.MasterTreasureChestIds.Should().Equal(GemChestId);

        Then("I expect the player saved with 1150 gems");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Gems == 1150)),
            Times.Once());
    }

    [Theory(DisplayName = "Quest finish should give nothing for a treasure chest when ")]
    [InlineData("it was opened in an earlier play", CandyChestId, true, true)]
    [InlineData("the quest is not cleared", CandyChestId, false, false)]
    [InlineData("its content is something the server does not keep yet", TitleChestId, true, false)]
    [InlineData("it has no content", EmptyChestId, true, false)]
    [InlineData("it belongs to another quest", 269999L, true, false)]
    public async Task Test19(string _, long chestId, bool isCleared, bool isOpenedBefore)
    {
        Given("the player opened the chest, maybe not for the first time");
        List<long> openedBefore = isOpenedBefore ? [chestId] : [];
        _player = _player! with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 5000, TreasureChestIds = openedBefore }],
        };
        _request.IsCleared = isCleared;
        _request.MasterTreasureChestIds = [chestId];
        _clearRewards = [];

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect no reward, and the same opened chests as before");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.Items.Should().BeEmpty();
        body.Reward.Gems.Should().BeEmpty();
        body.QuestChapter.MasterTreasureChestIds.Should().Equal(openedBefore);
    }

    [Theory(DisplayName = "Quest finish should take away the battle items the player used, also when the quest is lost, when the player has ")]
    [InlineData("more than was used", 5, true, 3)]
    [InlineData("less than was used", 1, true, 0)]
    [InlineData("more than was used and loses", 5, false, 3)]
    public async Task Test20(string _, int owned, bool isCleared, int expected)
    {
        Given("the player used two candies");
        _player = _player! with { Items = [new() { MasterId = CandyId, Quantity = owned }] };
        _request.ConsumeBattleItems = [new(CandyId, 2)];
        _request.IsCleared = isCleared;
        _clearRewards = [];

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect the new total of the candy, saved too");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.Items.Should().Equal(new TestItemViewModel { MasterItemId = 1010001, Quantity = expected });
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Items.Sum(item => item.Quantity) == expected)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should return one total for an item when the player used some and received some")]
    public async Task Test21()
    {
        Given("the player used one of five candies and found two in a chest");
        _player = _player! with { Items = [new() { MasterId = CandyId, Quantity = 5 }] };
        _request.ConsumeBattleItems = [new(CandyId, 1)];
        _request.MasterTreasureChestIds = [CandyChestId];
        _clearRewards = [];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect six candies");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.Items.Should().Equal(new TestItemViewModel { MasterItemId = 1010001, Quantity = 6 });
    }

    [Theory(DisplayName = "Quest finish should make sure the player has a candy for the battle item tutorial of 1-7, where the game waits until one is picked, when the player ")]
    [InlineData("clears 1-6 without one", 210010001106, true, 0, 1)]
    [InlineData("clears 1-6 with some", 210010001106, true, 3, 3)]
    [InlineData("does not clear 1-6", 210010001106, false, 0, 0)]
    [InlineData("loses 1-7 after using the last one", 210010001107, false, 0, 1)]
    [InlineData("clears 1-7", 210010001107, true, 0, 0)]
    [InlineData("clears an earlier quest", 210010001104, true, 0, 0)]
    public async Task Test22(string _, long chapterId, bool isCleared, int owned, int expected)
    {
        Given("a player who finishes the quest");
        _clearRewards = [];
        _request.MasterQuestChapterId = chapterId;
        _request.IsCleared = isCleared;
        _player = _player! with
        {
            Items = [new() { MasterId = CandyId, Quantity = owned }],
            QuestChapters = chapterId == 210010001107
                ? [new QuestChapterDataModel { MasterQuestChapterId = 210010001106, PlayCount = 1, ClearCount = 1 }]
                : [],
        };

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect this many candies to be saved, and the response to name them only when they changed");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.Items.Should().Equal(
            expected == owned ? [] : [new TestItemViewModel { MasterItemId = 1010001, Quantity = expected }]);
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Items.Sum(item => item.Quantity) == expected)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should change nothing when the player took a battle item along but did not use it")]
    public async Task Test23()
    {
        Given("the client reports the candy with a quantity of zero, as it does for an unused item");
        _player = _player! with { Items = [new() { MasterId = CandyId, Quantity = 1 }] };
        _request.ConsumeBattleItems = [new(CandyId, 0)];
        _clearRewards = [];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect no new totals, and the candy kept");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.Items.Should().BeEmpty();
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Items.Single().Quantity == 1)),
            Times.Once());
    }
}
