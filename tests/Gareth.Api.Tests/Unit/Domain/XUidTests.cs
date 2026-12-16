using Gareth.Domain.Identity;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Domain;

public class XUidTests
{
    [Fact(DisplayName = "XUid should be the x_uid base plus the account number")]
    public void Test1()
    {
        When("I make the x_uid of account 1");
        var xuid = XUid.For(AccountNumber.From(1));

        Then("I expect 1000000000000001");
        xuid.ToString().Should().Be("1000000000000001");
    }

    [Fact(DisplayName = "XUid should parse back to its account number")]
    public void Test2()
    {
        When("I parse an x_uid");
        var xuid = XUid.Parse("1000000000000042");

        Then("I expect account number 42");
        xuid.AccountNumber.Should().Be(AccountNumber.From(42));
    }

    [Theory(DisplayName = "XUid should refuse text that ")]
    [InlineData("is missing", null)]
    [InlineData("is not a number", "abc")]
    [InlineData("is signed", "+1000000000000001")]
    [InlineData("has spaces", " 1000000000000001")]
    [InlineData("is the base itself", "1000000000000000")]
    [InlineData("is a user id", "1000001")]
    public void Test3(string _, string? text)
    {
        When("I parse the text");
        var parse = () => XUid.Parse(text);

        Then("I expect an invalid x_uid error");
        parse.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.XUidInvalid);
    }
}
