using System.Text.Json;
using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Protocol;

public class RewardStructViewModelTests
{
    private static readonly QuestRewardMasterInfo LotteryEquipmentReward = new(411300200001, 420013002000, RewardType.LotteryEquipment, 520001002000, 1);

    private static readonly QuestRewardMasterInfo RolledItemReward = new(418100001101, 420081000011, RewardType.Item, 1041001, 1);

    [Fact(DisplayName = "A lottery equipment reward should list the rolled rewards, never itself, because the client expands each of them and would recurse until the stack overflows")]
    public void Test1()
    {
        Given("a lottery equipment clear reward that rolled an item reward");
        var roll = new LotteryEquipmentRoll(LotteryEquipmentReward, [RolledItemReward], []);

        When("I build the reward struct");
        var reward = SentFor(new GrantedRewards([], [], null) { LotteryEquipmentRolls = [roll] });

        Then("I expect the entry to list only the rolled reward and no equipment");
        reward.LotteryEquipmentRewards.Should().ContainSingle().Which.Should().BeEquivalentTo(new TestLotteryEquipmentRewardViewModel
        {
            MasterRewardId = LotteryEquipmentReward.MasterRewardId,
            MasterRewardIds = [RolledItemReward.MasterRewardId],
            UserEquipmentIds = [],
        });
    }

    [Fact(DisplayName = "The items and points of a reward should be the player's new totals, because the client replaces its own amounts with them")]
    public void Test2()
    {
        Given("a reward of one item for a player who now has seven, and 1150 lucre in total");
        var granted = new GrantedRewards(
            [new Balance(RolledItemReward.RewardItemId, 7)], [new Balance(Balances.LucrePointId, 1150)], null);

        When("I build the reward struct");
        var reward = SentFor(granted);

        Then("I expect the totals");
        reward.Items.Should().Equal(new TestItemViewModel { MasterItemId = RolledItemReward.RewardItemId, Quantity = 7 });
        reward.Points.Should().Equal(new TestPointViewModel { MasterPointId = Balances.LucrePointId, Quantity = 1150 });
    }

    [Theory(DisplayName = "The gems of a reward should be ")]
    [InlineData("the player's new balance as free gems when the reward gave gems, because the client sets its balance to the first entry", 2800, true)]
    [InlineData("left out when the reward gave none, because the client would set its balance to the entry", null, false)]
    public void Test3(string _, int? gems, bool listed)
    {
        Given("a reward that leaves the player with the given gem balance");
        var granted = new GrantedRewards([], [], gems);

        When("I build the reward struct");
        var reward = SentFor(granted);

        Then("I expect the balance, or nothing");
        reward.Gems.Should().Equal(listed ? [new TestGemViewModel { ChargeAmount = 0, FreeAmount = 2800 }] : []);
    }

    [Fact(DisplayName = "The weapons of a reward should be the weapons it gave, with when the player got them")]
    public void Test4()
    {
        Given("a reward that gave a lance");
        var granted = new GrantedRewards([], [], null) { Weapons = [new PlayerWeapon(3201000052, DateTimeOffset.FromUnixTimeSeconds(1671000000))] };

        When("I build the reward struct");
        var reward = SentFor(granted);

        Then("I expect the lance");
        reward.Weapons.Should().Equal(new TestWeaponViewModel { MasterWeaponId = 3201000052, RegisteredAt = 1671000000 });
    }

    private static TestRewardViewModel SentFor(GrantedRewards granted) =>
        JsonSerializer.Deserialize<TestRewardViewModel>(
            JsonSerializer.Serialize(RewardStructViewModel.Empty.WithRewards(granted), GameJson.Options), TestJson.Options)!;
}
