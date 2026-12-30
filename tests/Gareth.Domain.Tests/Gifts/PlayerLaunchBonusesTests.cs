using Gareth.Domain.Gifts;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Gifts;

public class PlayerLaunchBonusesTests
{
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private readonly Player _player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);

    public PlayerLaunchBonusesTests()
    {
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => [new QuestRewardMasterInfo(1, groupId, RewardType.Item, groupId, 5)]);
    }

    [Fact(DisplayName = "Player should get each launch bonus as its own gift, which waits 30 days")]
    public void Test1()
    {
        When("I send the launch bonuses");
        var isSent = _player.SendLaunchBonuses(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect one pre-registration gift for each reward group, in order, and nothing in the inventory");
        isSent.Should().BeTrue();
        _player.Gifts.Should().Equal(Player.LaunchBonusRewardGroupIds.Select((groupId, index) =>
            new GiftRecord($"g{index + 1:D8}", RewardType.Item, groupId, 5, GiftReasons.PreRegistration, Defaults.UtcNow)));
        _player.Gifts.Should().OnlyContain(gift => gift.ExpiresAt == Defaults.UtcNow.AddDays(30));
        _player.Items.Of(Player.LaunchBonusRewardGroupIds[0]).Quantity.Should().Be(0);
    }

    [Fact(DisplayName = "Player should not get the launch bonuses again after moving to another server")]
    public void Test2()
    {
        Given("a player who got them, moved to another server");
        _player.SendLaunchBonuses(_masterDataProviderMock.Object, Defaults.UtcNow);
        var moved = _player.WithoutServerTies();
        var before = moved.Gifts.Count;

        When("I send the launch bonuses there");
        var isSent = moved.SendLaunchBonuses(_masterDataProviderMock.Object, Defaults.UtcNow);

        Then("I expect none sent");
        isSent.Should().BeFalse();
        moved.Gifts.Should().HaveCount(before);
    }
}
