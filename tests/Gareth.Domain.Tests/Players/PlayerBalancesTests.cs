using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Players;

public sealed class PlayerBalancesTests
{
    [Fact(DisplayName = "A player's free crystals should be edited without a gem spend")]
    public void Test1()
    {
        Given("an enrolled player");
        var player = Player.Enroll(AccountNumber.From(1), Defaults.RegisteredAt);

        When("I edit the free crystals from 0 to 456");
        var changed = player.EditFreeCrystals(new BalanceEdit(0, 456));

        Then("I expect the new balance and no spend history");
        changed.Should().BeTrue();
        player.Gems.Should().Be(456);
        player.GemSpends.Should().BeEmpty();
    }

    [Fact(DisplayName = "A player's Lucre should leave no stored points when it is edited to zero")]
    public void Test2()
    {
        Given("a player with 123 Lucre");
        var player = Player.Enroll(AccountNumber.From(1), Defaults.RegisteredAt);
        player.EditLucre(new BalanceEdit(0, 123));

        When("I edit the Lucre to zero");
        var changed = player.EditLucre(new BalanceEdit(123, 0));

        Then("I expect no points left");
        changed.Should().BeTrue();
        player.Points.All.Should().BeEmpty();
    }

    [Theory(DisplayName = "A player's Lucre should not be edited when ")]
    [InlineData("the new amount is negative", 0, -1, GameErrorType.AccountBalanceInvalid)]
    [InlineData("the new amount is above the limit", 0, 1_000_000_000, GameErrorType.AccountBalanceInvalid)]
    [InlineData("the expected amount is negative", -1, 5, GameErrorType.AccountBalanceInvalid)]
    [InlineData("the player no longer has the expected amount", 7, 5, GameErrorType.AccountBalanceChanged)]
    public void Test3(string _, int expected, int amount, GameErrorType error)
    {
        Given("an enrolled player with no Lucre");
        var player = Player.Enroll(AccountNumber.From(1), Defaults.RegisteredAt);

        When("I edit the Lucre");
        var edit = () => player.EditLucre(new BalanceEdit(expected, amount));

        Then("I expect the refusal and no points");
        edit.Should().Throw<GameException>().Which.ErrorType.Should().Be(error);
        player.Points.All.Should().BeEmpty();
    }

    [Theory(DisplayName = "A player's free crystals should not be edited when the new amount is ")]
    [InlineData("negative", -1)]
    [InlineData("above the limit", 1_000_000_000)]
    public void Test4(string _, int amount)
    {
        Given("an enrolled player");
        var player = Player.Enroll(AccountNumber.From(1), Defaults.RegisteredAt);

        When("I edit the free crystals");
        var edit = () => player.EditFreeCrystals(new BalanceEdit(0, amount));

        Then("I expect the refusal and no crystals");
        edit.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.AccountBalanceInvalid);
        player.Gems.Should().Be(0);
    }

    [Fact(DisplayName = "A player's Lucre should count as unchanged when it is edited to the same amount")]
    public void Test5()
    {
        Given("a player with 123 Lucre");
        var player = Player.Enroll(AccountNumber.From(1), Defaults.RegisteredAt);
        player.EditLucre(new BalanceEdit(0, 123));

        When("I edit the Lucre to 123 again");
        var changed = player.EditLucre(new BalanceEdit(123, 123));

        Then("I expect no change");
        changed.Should().BeFalse();
        player.Points.Of(Balances.LucrePointId).Quantity.Should().Be(123);
    }
}
