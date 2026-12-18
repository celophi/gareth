using System.Text.Json;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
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
        var roll = new LotteryEquipmentRoll(LotteryEquipmentReward, [RolledItemReward], []);

        When("I build the reward struct");
        var json = JsonSerializer.SerializeToElement(
            RewardStructViewModel.Empty.WithRewards(new GrantedRewards([LotteryEquipmentReward], [roll], [], [])));

        Then("I expect the entry to list only the rolled reward and no equipment");
        var entry = json.GetProperty("LotteryEquipmentRewards").EnumerateArray().Single();
        entry.GetProperty("masterRewardId").GetInt64().Should().Be(LotteryEquipmentReward.MasterRewardId);
        entry.GetProperty("masterRewardIds").EnumerateArray().Select(id => id.GetInt64())
            .Should().Equal(RolledItemReward.MasterRewardId);
        entry.GetProperty("userEquipmentIds").GetArrayLength().Should().Be(0);
    }

    [Fact(DisplayName = "The items and points of a reward should be the player's new totals, because the client replaces its own amounts with them")]
    public void Test2()
    {
        Given("a reward of one item for a player who now has seven, and 1150 lucre in total");
        var granted = new GrantedRewards(
            [RolledItemReward], [], [new Balance(RolledItemReward.RewardItemId, 7)], [new Balance(Balances.LucrePointId, 1150)]);

        When("I build the reward struct");
        var reward = RewardStructViewModel.Empty.WithRewards(granted);

        Then("I expect the totals");
        reward.Items.Should().Equal(new ItemStructViewModel(RolledItemReward.RewardItemId, 7));
        reward.Points.Should().Equal(new PointStructViewModel(Balances.LucrePointId, 1150));
    }
}
