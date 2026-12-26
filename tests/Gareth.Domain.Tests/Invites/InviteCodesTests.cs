using Gareth.Domain.Invites;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Invites;

public class InviteCodesTests
{
    [Theory(DisplayName = "Invite codes should turn back into the account number they were made from, for account ")]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(123456)]
    [InlineData(1125899906842623)]
    [InlineData(long.MaxValue)]
    public void Test1(long accountNumber)
    {
        Given("the code of the account");
        var code = InviteCodes.Of(AccountNumber.From(accountNumber));

        When("I read it back");
        var number = InviteCodes.NumberOf(code);

        Then("I expect sixteen characters, as the game's code box takes, and the same account");
        code.Should().HaveLength(InviteCodes.Length).And.MatchRegex("^[a-hj-np-z2-9]{16}$");
        number.Should().Be(AccountNumber.From(accountNumber));
    }

    [Fact(DisplayName = "Invite codes should look unrelated for neighbouring accounts")]
    public void Test2()
    {
        Given("the code of account 1");
        var first = InviteCodes.Of(AccountNumber.From(1));

        When("I make the code of account 2");
        var second = InviteCodes.Of(AccountNumber.From(2));

        Then("I expect them to differ in more than the last character");
        first[..^1].Should().NotBe(second[..^1]);
    }

    [Fact(DisplayName = "Invite codes should read a code typed in upper case with spaces around it")]
    public void Test3()
    {
        Given("the code of account 7");
        var code = InviteCodes.Of(AccountNumber.From(7));

        When("I read it in upper case with spaces");
        var number = InviteCodes.NumberOf($"  {code.ToUpperInvariant()} ");

        Then("I expect account 7");
        number.Should().Be(AccountNumber.From(7));
    }

    [Theory(DisplayName = "Invite codes should read no account from ")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ABCDEFGHJKLMNPQ")]
    [InlineData("ABCDEFGHJKLMNPQRS")]
    [InlineData("ABCDEFGHJKLMNPQ1")]
    [InlineData("ABCDEFGHJKLMNPQO")]
    [InlineData("AAAAAAAAAAAAAAAA")]
    [InlineData("9999999999999999")]
    public void Test4(string? code)
    {
        When("I read a code that is missing, the wrong length, has a character the codes never use, is all zeros, or is past the last account");
        var number = InviteCodes.NumberOf(code);

        Then("I expect no account");
        number.Should().BeNull();
    }
}
