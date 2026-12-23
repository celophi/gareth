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
        [new Balance(Balances.LucrePointId, 1_000), new Balance(SkeinId, 3)],
        []);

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

    [Fact(DisplayName = "A wallet should refuse a negative gem cost")]
    public void Test5()
    {
        Given("a wallet with 100 gems");
        var wallet = _wallet;

        When("I attempt to spend a negative number of gems");
        var spend = () => wallet.SpendGems(-1, "A harvest", "Lottery 6002000101", Defaults.UtcNow);

        Then("I expect the cost refused, no balance change and nothing in the history");
        spend.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("cost");
        wallet.Gems.Should().Be(100);
        wallet.GemSpends.Should().BeEmpty();
    }

    [Fact(DisplayName = "A wallet should not record a spend of nothing")]
    public void Test6()
    {
        Given("a wallet with 100 gems");
        var wallet = _wallet;

        When("I spend nothing");
        wallet.SpendGems(0, "A harvest", "Lottery 6002000101", Defaults.UtcNow);

        Then("I expect no balance change and nothing in the history");
        wallet.Gems.Should().Be(100);
        wallet.GemSpends.Should().BeEmpty();
    }

    [Fact(DisplayName = "A wallet should not record a spend it refuses, and name the spend's details in the error")]
    public void Test7()
    {
        Given("a wallet with 100 gems");
        var wallet = _wallet;

        When("I attempt to spend more than I have");
        var overspend = () => wallet.SpendGems(101, "A harvest", "Lottery 6002000101", Defaults.UtcNow);

        Then("I expect the spend refused with its details, no balance change and nothing in the history");
        overspend.Should().Throw<GameException>().Which.Details.Should().Be("Lottery 6002000101 costs 101 gems; the player has 100.");
        wallet.Gems.Should().Be(100);
        wallet.GemSpends.Should().BeEmpty();
    }

    [Fact(DisplayName = "A wallet should keep the newest one thousand gem spends in order")]
    public void Test8()
    {
        Given("a wallet that has already recorded one thousand spends, newest first");
        var wallet = new Wallet(
            1,
            [],
            [],
            Enumerable.Range(0, Wallet.GemSpendHistoryLimit).Select(index => new GemSpend(1, $"Spend {index}", Defaults.UtcNow.AddSeconds(-1 - index))));

        When("I spend one more gem");
        wallet.SpendGems(1, "Newest", "Newest", Defaults.UtcNow);

        Then("I expect the new spend first and the oldest one dropped");
        wallet.GemSpends.Should().HaveCount(Wallet.GemSpendHistoryLimit);
        wallet.GemSpends[0].Purpose.Should().Be("Newest");
        wallet.GemSpends[^1].Purpose.Should().Be($"Spend {Wallet.GemSpendHistoryLimit - 2}");
    }

    [Fact(DisplayName = "A wallet should drop spends older than three months when it records a new one")]
    public void Test9()
    {
        Given("a spend exactly three months old and one a second older");
        var oldest = Wallet.OldestGemSpendKeptAt(Defaults.UtcNow);
        var wallet = new Wallet(
            100,
            [],
            [],
            [new GemSpend(10, "Three months old", oldest), new GemSpend(10, "Too old", oldest.AddSeconds(-1))]);

        When("I spend 30 gems");
        wallet.SpendGems(30, "A harvest", "Lottery 6002000101", Defaults.UtcNow);

        Then("I expect the new spend and the three-month-old one, but not the older one");
        wallet.GemSpends.Should().Equal(
            new GemSpend(30, "A harvest", Defaults.UtcNow),
            new GemSpend(10, "Three months old", oldest));
    }
}
