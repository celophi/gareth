using Gareth.Domain.Inventories;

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
}
