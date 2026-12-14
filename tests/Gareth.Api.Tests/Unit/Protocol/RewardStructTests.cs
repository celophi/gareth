using System.Text.Json;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Api.Tests.Unit.Protocol;

public class RewardStructTests
{
    private static readonly QuestRewardMasterInfo LotteryEquipmentReward = new(411300200001, 420013002000, 6, 520001002000, 1);

    private static readonly QuestRewardMasterInfo RolledItemReward = new(418100001101, 420081000011, 2, 1041001, 1);

    [Fact(DisplayName = "A lottery equipment reward should list the rolled rewards, never itself, because the client expands each of them and would recurse until the stack overflows")]
    public void Test1()
    {
        Given("a lottery equipment clear reward that rolled an item reward");
        var roll = new LotteryEquipmentRoll(LotteryEquipmentReward, [RolledItemReward]);

        When("I build the reward struct");
        var json = JsonSerializer.SerializeToElement(
            RewardStructViewModel.Empty.WithQuestRewards([LotteryEquipmentReward], [roll]));

        Then("I expect the entry to list only the rolled reward and no equipment");
        var entry = json.GetProperty("LotteryEquipmentRewards").EnumerateArray().Single();
        entry.GetProperty("masterRewardId").GetInt64().Should().Be(LotteryEquipmentReward.MasterRewardId);
        entry.GetProperty("masterRewardIds").EnumerateArray().Select(id => id.GetInt64())
            .Should().Equal(RolledItemReward.MasterRewardId);
        entry.GetProperty("userEquipmentIds").GetArrayLength().Should().Be(0);
    }

    [Fact(DisplayName = "A rolled item reward should also be granted as an item")]
    public void Test2()
    {
        Given("a lottery equipment clear reward that rolled an item reward");
        var roll = new LotteryEquipmentRoll(LotteryEquipmentReward, [RolledItemReward]);

        When("I build the reward struct");
        var json = JsonSerializer.SerializeToElement(
            RewardStructViewModel.Empty.WithQuestRewards([LotteryEquipmentReward], [roll]));

        Then("I expect the rolled item in the items");
        var item = json.GetProperty("Items").EnumerateArray().Single();
        item.GetProperty("masterItemId").GetInt64().Should().Be(RolledItemReward.RewardItemId);
        item.GetProperty("quantity").GetInt32().Should().Be(1);
    }
}
