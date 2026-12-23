using Gareth.Domain.Inventories;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Inventories;

public class WalletTests
{
    private const long HammerId = 1130001;
    private const long StoneId = 1120001;
    private const long SkeinId = 401030101;

    private readonly Wallet _wallet = new(
        100,
        [new Balance(HammerId, 1), new Balance(StoneId, 5)],
        [new Balance(Balances.LucrePointId, 1_000), new Balance(SkeinId, 3)]);

    [Fact(DisplayName = "A wallet should stop gems at the limit")]
    public void Test1()
    {
        Given("a wallet with 100 gems");
        var wallet = _wallet;

        When("I receive more gems than the limit");
        var gems = wallet.ReceiveGems(Wallet.GemLimit);

        Then("I expect the limit");
        gems.Should().Be(Wallet.GemLimit);
    }

    [Fact(DisplayName = "A wallet should take both the items and the lucre when it can pay")]
    public void Test2()
    {
        Given("a wallet with 1 hammer, 5 stones and 1,000 lucre");
        var wallet = _wallet;

        When("I pay 1 hammer, 2 stones and 400 lucre");
        wallet.Pay([new Balance(HammerId, 1), new Balance(StoneId, 2)], 400);

        Then("I expect 0 hammers, 3 stones and 600 lucre");
        wallet.Items.Of(HammerId).Quantity.Should().Be(0);
        wallet.Items.Of(StoneId).Quantity.Should().Be(3);
        wallet.Lucre.Quantity.Should().Be(600);
    }

    [Fact(DisplayName = "A wallet should return the point that is left after spending it")]
    public void Test3()
    {
        Given("a wallet with 3 skeins");
        var wallet = _wallet;

        When("I spend 2 skeins");
        var left = wallet.SpendPoint(new Balance(SkeinId, 2));

        Then("I expect 1 skein left");
        left.Should().Be(new Balance(SkeinId, 1));
    }

    [Fact(DisplayName = "An empty wallet should hold nothing")]
    public void Test4()
    {
        When("I make an empty wallet");
        var wallet = Wallet.Empty;

        Then("I expect no gems, items or points");
        wallet.Should().BeEquivalentTo(new { Gems = 0, Lucre = new Balance(Balances.LucrePointId, 0) });
        wallet.Items.All.Should().BeEmpty();
        wallet.Points.All.Should().BeEmpty();
    }

    [Fact(DisplayName = "A wallet should record a successful gem spend with its amount, purpose and time")]
    public void Test5()
    {
        Given("a wallet with 100 gems");
        var wallet = _wallet;

        When("I spend 30 gems on a lottery");
        var remaining = wallet.SpendGems(30, "Lottery 6002000101", Defaults.UtcNow);

        Then("I expect the balance and a matching spend record");
        remaining.Should().Be(70);
        wallet.GemSpends.Should().Equal(new GemSpend(30, "Lottery 6002000101", Defaults.UtcNow));
    }

    [Fact(DisplayName = "A wallet should record only successful positive gem spends")]
    public void Test6()
    {
        Given("a wallet with 100 gems");
        var wallet = _wallet;

        When("I spend nothing and then attempt to spend more than I have");
        wallet.SpendGems(0, "Free action", Defaults.UtcNow);
        var overspend = () => wallet.SpendGems(101, "Too expensive", Defaults.UtcNow);

        Then("I expect neither action in the history and no balance change");
        overspend.Should().Throw<GameException>();
        wallet.Gems.Should().Be(100);
        wallet.GemSpends.Should().BeEmpty();
    }

    [Fact(DisplayName = "A wallet should keep the newest one thousand gem spends in order")]
    public void Test7()
    {
        Given("a wallet with enough gems for one thousand and one spends");
        var wallet = new Wallet(Wallet.GemSpendHistoryLimit + 1, [], []);

        When("I spend one gem repeatedly");
        for (var index = 0; index <= Wallet.GemSpendHistoryLimit; index++)
        {
            wallet.SpendGems(1, $"Spend {index}", Defaults.UtcNow.AddSeconds(index));
        }

        Then("I expect the newest records and no oldest record");
        wallet.GemSpends.Should().HaveCount(Wallet.GemSpendHistoryLimit);
        wallet.GemSpends[0].Purpose.Should().Be($"Spend {Wallet.GemSpendHistoryLimit}");
        wallet.GemSpends[^1].Purpose.Should().Be("Spend 1");
    }
}
