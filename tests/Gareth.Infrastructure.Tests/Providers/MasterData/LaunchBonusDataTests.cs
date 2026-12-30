using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;

namespace Gareth.Infrastructure.Tests.Providers.MasterData;

public class LaunchBonusDataTests
{
    [Trait(GameData.Trait, GameData.Value)]
    [Fact(DisplayName = "Launch bonuses should be the eight rewards Square Enix announced, which the game's real tables mark as gifts")]
    public void Test1()
    {
        Given("the game's extracted master data");
        var provider = ExtractedMasterData.Require();

        When("I read the launch bonus reward groups");
        var rewards = Player.LaunchBonusRewardGroupIds.SelectMany(provider.QuestRewardsOf).ToList();

        Then("I expect 2,700 crystals in three gifts, Primm, a memory gem, two icons and 100 orbs, all gifts");
        rewards.Should().OnlyContain(reward => reward.IsGift);
        rewards.Select(reward => reward.Reward).Should().Equal(
            new Reward(RewardType.Gem, 0, 800),
            new Reward(RewardType.Gem, 0, 900),
            new Reward(RewardType.Character, 600210202002, 1),
            new Reward(RewardType.Gem, 0, 1000),
            new Reward(RewardType.MemoryGem, 4001111009, 1),
            new Reward(RewardType.Character, 600270001004, 1),
            new Reward(RewardType.Character, 600270019004, 1),
            new Reward(RewardType.Item, 1070001, 100));
    }

    [Trait(GameData.Trait, GameData.Value)]
    [Fact(DisplayName = "Player should own every launch bonus after collecting the gifts with the game's real tables")]
    public void Test2()
    {
        Given("a new player whose launch bonuses wait in the gift box");
        var provider = ExtractedMasterData.Require();
        var player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
        player.SendLaunchBonuses(provider, Defaults.UtcNow);

        When("the player collects them all");
        player.ReceiveGifts([.. player.Gifts.Select(gift => gift.GiftId)], provider, Defaults.UtcNow);

        Then("I expect each reward owned, with the stars the announcement gives them");
        player.Gems.Should().Be(2700);
        player.Items.Of(1070001).Quantity.Should().Be(100);
        player.MemoryGems.Should().ContainSingle().Which.MasterMemoryGemId.Should().Be(4001111009);
        provider.FindMemoryGem(4001111009)!.Rarity.Should().Be(4);
        player.Characters.Select(character => (character.MasterCharacterId, character.Rarity)).Should().Equal(
            (600210202002, 3), (600270001004, 4), (600270019004, 4));
        player.Characters[0].MasterWeaponId.Should().Be(3201000023);

        Then("I expect nothing left in the gift box");
        player.Gifts.Should().BeEmpty();
    }
}
