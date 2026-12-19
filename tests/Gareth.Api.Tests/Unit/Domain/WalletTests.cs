using Gareth.Domain.Inventories;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Domain;

public class WalletTests
{
    private const long HammerId = 1130001;
    private const long StoneId = 1120001;
    private const long SkeinId = 401030101;

    private readonly Wallet _wallet = new(
        100,
        [new Balance(HammerId, 1), new Balance(StoneId, 5)],
        [new Balance(Balances.LucrePointId, 1_000), new Balance(SkeinId, 3)]);

    [Fact(DisplayName = "A wallet should take gems it has and return what is left")]
    public void Test1()
    {
        Given("a wallet with 100 gems");
        var wallet = _wallet;

        When("I spend 30 gems");
        var left = wallet.SpendGems(30, "A refill");

        Then("I expect 70 left");
        left.Should().Be(70);
        wallet.Gems.Should().Be(70);
    }

    [Fact(DisplayName = "A wallet should refuse gems it doesn't have, name the purpose, and keep its gems")]
    public void Test2()
    {
        Given("a wallet with 100 gems");
        var wallet = _wallet;

        When("I spend 300 gems on a harvest");
        var spend = () => wallet.SpendGems(300, "Lottery 6002");

        Then("I expect GemsInsufficient with the purpose, and 100 gems kept");
        spend.Should().Throw<GameException>().Which.Should().BeEquivalentTo(new
        {
            ErrorType = GameErrorType.GemsInsufficient,
            Details = "Lottery 6002 costs 300 gems; the player has 100.",
        });
        wallet.Gems.Should().Be(100);
    }

    [Fact(DisplayName = "A wallet should stop gems at the limit")]
    public void Test3()
    {
        Given("a wallet with 100 gems");
        var wallet = _wallet;

        When("I receive more gems than the limit");
        var gems = wallet.ReceiveGems(Wallet.GemLimit);

        Then("I expect the limit");
        gems.Should().Be(Wallet.GemLimit);
    }

    [Theory(DisplayName = "A wallet should refuse to pay ")]
    [InlineData("when the items are short, before taking the lucre", 2, 100, GameErrorType.ItemsInsufficient)]
    [InlineData("when the lucre is short, before taking the items", 1, 5_000, GameErrorType.LucreInsufficient)]
    public void Test4(string _, int hammers, int lucre, GameErrorType expected)
    {
        Given("a wallet with 1 hammer and 1,000 lucre");
        var wallet = _wallet;

        When("I pay hammers and lucre");
        var pay = () => wallet.Pay([new Balance(HammerId, hammers)], lucre);

        Then("I expect the refusal, with nothing taken");
        pay.Should().Throw<GameException>().Which.ErrorType.Should().Be(expected);
        wallet.Items.Of(HammerId).Quantity.Should().Be(1);
        wallet.Lucre.Quantity.Should().Be(1_000);
    }

    [Fact(DisplayName = "A wallet should take both the items and the lucre when it can pay")]
    public void Test5()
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

    [Theory(DisplayName = "A wallet should refuse a point it doesn't have enough of with ")]
    [InlineData("LucreInsufficient for lucre", Balances.LucrePointId, GameErrorType.LucreInsufficient)]
    [InlineData("PointsInsufficient for another point", SkeinId, GameErrorType.PointsInsufficient)]
    public void Test6(string _, long pointId, GameErrorType expected)
    {
        Given("a wallet with 1,000 lucre and 3 skeins");
        var wallet = _wallet;

        When("I spend 5,000 of the point");
        var spend = () => wallet.SpendPoint(new Balance(pointId, 5_000), "Exchange 1");

        Then("I expect the refusal with its details");
        spend.Should().Throw<GameException>().Which.Should().BeEquivalentTo(new { ErrorType = expected, Details = "Exchange 1" });
    }

    [Fact(DisplayName = "A wallet should return the point that is left after spending it")]
    public void Test7()
    {
        Given("a wallet with 3 skeins");
        var wallet = _wallet;

        When("I spend 2 skeins");
        var left = wallet.SpendPoint(new Balance(SkeinId, 2));

        Then("I expect 1 skein left");
        left.Should().Be(new Balance(SkeinId, 1));
    }

    [Fact(DisplayName = "A wallet should refuse items it doesn't have with the details given")]
    public void Test8()
    {
        Given("a wallet with 5 stones");
        var wallet = _wallet;

        When("I spend 6 stones");
        var spend = () => wallet.SpendItems([new Balance(StoneId, 6)], "Lottery 1 costs 6");

        Then("I expect ItemsInsufficient with the details, and 5 stones kept");
        spend.Should().Throw<GameException>().Which.Should().BeEquivalentTo(new
        {
            ErrorType = GameErrorType.ItemsInsufficient,
            Details = "Lottery 1 costs 6",
        });
        wallet.Items.Of(StoneId).Quantity.Should().Be(5);
    }

    [Fact(DisplayName = "A wallet should use up items without going below zero")]
    public void Test9()
    {
        Given("a wallet with 5 stones");
        var wallet = _wallet;

        When("I use 8 stones");
        var left = wallet.UseItems([new Balance(StoneId, 8)]);

        Then("I expect 0 stones");
        left.Should().Equal(new Balance(StoneId, 0));
    }

    [Fact(DisplayName = "An empty wallet should hold nothing")]
    public void Test10()
    {
        When("I make an empty wallet");
        var wallet = Wallet.Empty;

        Then("I expect no gems, items or points");
        wallet.Should().BeEquivalentTo(new { Gems = 0, Lucre = new Balance(Balances.LucrePointId, 0) });
        wallet.Items.All.Should().BeEmpty();
        wallet.Points.All.Should().BeEmpty();
    }
}
