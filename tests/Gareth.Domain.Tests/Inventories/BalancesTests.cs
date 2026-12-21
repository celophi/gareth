using Gareth.Domain.Inventories;

namespace Gareth.Domain.Tests.Inventories;

public class BalancesTests
{
    private readonly Balances _balances = new([new(1, 90), new(2, 5)], 100);

    [Fact(DisplayName = "Balances should add up what is received, and return the new totals of what changed only, when the same thing is received twice")]
    public void Test1()
    {
        When("I receive two amounts of the second and one of a new one");
        var totals = _balances.Receive([new(2, 3), new(3, 7), new(2, 4)]);

        Then("I expect the totals of these two");
        totals.Should().Equal(new Balance(2, 12), new Balance(3, 7));
        _balances.All.Should().Equal(new Balance(1, 90), new Balance(2, 12), new Balance(3, 7));
    }

    [Fact(DisplayName = "Balances should stop at the limit when more than fits is received")]
    public void Test2()
    {
        When("I receive more than fits, and more than a whole number can hold");
        var totals = _balances.Receive([new(1, 11), new(2, int.MaxValue), new(2, int.MaxValue)]);

        Then("I expect the limit");
        totals.Should().Equal(new Balance(1, 100), new Balance(2, 100));
    }

    [Fact(DisplayName = "Balances should ignore what is received when the amount is not above zero")]
    public void Test3()
    {
        When("I receive nothing and less than nothing");
        var totals = _balances.Receive([new(1, 0), new(2, -5)]);

        Then("I expect no change");
        totals.Should().BeEmpty();
        _balances.Of(2).Quantity.Should().Be(5);
    }

    [Fact(DisplayName = "Balances should stop at zero, and return the new totals of what changed, when more is used than there is")]
    public void Test4()
    {
        When("I use some of the first and more than all of the second");
        var totals = _balances.Use([new(1, 10), new(2, 3), new(2, 3)]);

        Then("I expect the rest of the first and none of the second");
        totals.Should().Equal(new Balance(1, 80), new Balance(2, 0));
        _balances.All.Should().Equal(new Balance(1, 80));
    }

    [Fact(DisplayName = "Balances should spend nothing when there is too little of one of several things")]
    public void Test5()
    {
        When("I spend more of the second than there is, split over two amounts");
        var isSpent = _balances.TrySpend([new(1, 10), new(2, 3), new(2, 3)]);

        Then("I expect nothing to be spent");
        isSpent.Should().BeFalse();
        _balances.All.Should().Equal(new Balance(1, 90), new Balance(2, 5));
    }

    [Fact(DisplayName = "Balances should no longer list a thing when all of it is spent")]
    public void Test6()
    {
        When("I spend all of the second");
        var isSpent = _balances.TrySpend([new(1, 10), new(2, 5)]);

        Then("I expect the rest of the first only");
        isSpent.Should().BeTrue();
        _balances.All.Should().Equal(new Balance(1, 80));
    }
}
