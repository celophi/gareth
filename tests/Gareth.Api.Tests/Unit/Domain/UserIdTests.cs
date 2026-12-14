using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Domain;

public class UserIdTests
{
    [Fact(DisplayName = "User id should be the user id base plus the account number")]
    public void Test1()
    {
        When("I make the user id of account 1");
        var userId = UserId.For(AccountNumber.From(1));

        Then("I expect 1000001");
        userId.Value.Should().Be(1000001);
    }

    [Fact(DisplayName = "User id should parse back to its account number")]
    public void Test2()
    {
        When("I parse a user id");
        var userId = UserId.Parse("1000042");

        Then("I expect account number 42");
        userId.AccountNumber.Should().Be(AccountNumber.From(42));
    }

    [Theory(DisplayName = "User id should refuse text that ")]
    [InlineData("is missing", null)]
    [InlineData("is not a number", "abc")]
    [InlineData("is the base itself", "1000000")]
    [InlineData("is an x_uid", "1000000000000001")]
    public void Test3(string _, string? text)
    {
        When("I parse the text");
        var parse = () => UserId.Parse(text);

        Then("I expect an invalid player id error");
        parse.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.PlayerIdInvalid);
    }
}
