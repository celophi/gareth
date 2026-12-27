using Gareth.Domain.Identity;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Identity;

public class DataTransferTests
{
    private const string Password = "mVGZwWJL";

    private static readonly DateTimeOffset Now = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Seed = new("00010203-0405-0607-0809-0a0b0c0d0e0f");
    private static readonly Guid Salt = new("f0e1d2c3-b4a5-9687-7869-5a4b3c2d1e0f");
    private static readonly DataTransferVerification Verification =
        new("token-1", GglUuid.New(new Guid("11111111-2222-3333-4444-555555555555")), Now);

    [Fact(DisplayName = "Issue should make a twelve letter code from the seed, without letters that look alike")]
    public void Test1()
    {
        When("I issue a code for account 3");
        var transfer = DataTransfer.Issue(AccountNumber.From(3), Seed, Now);

        Then("I expect the code the seed's first twelve bytes pick");
        transfer.Code.Should().Be("DCBAFEHGJKLM");
        transfer.Number.Should().Be(AccountNumber.From(3));
        transfer.IssuedAt.Should().Be(Now);
        transfer.PasswordHash.Should().BeNull();
    }

    [Theory(DisplayName = "NormalizedCode should ")]
    [InlineData("trim and upper case a typed code", " abcdefghjklm ", "ABCDEFGHJKLM")]
    [InlineData("make a missing code empty", null, "")]
    public void Test2(string _, string? typed, string expected)
    {
        When("I normalize the code");
        var code = DataTransfer.NormalizedCode(typed);

        Then("I expect the normalized code");
        code.Should().Be(expected);
    }

    [Theory(DisplayName = "WithPassword should refuse a password that is ")]
    [InlineData("missing", null)]
    [InlineData("empty", "")]
    public void Test3(string _, string? password)
    {
        When("I set the password");
        var set = () => Issued().WithPassword(password, Salt);

        Then("I expect an invalid password error");
        set.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.TransferPasswordInvalid);
    }

    [Fact(DisplayName = "WithPassword should keep a salted hash, not the password")]
    public void Test4()
    {
        When("I set the password");
        var transfer = Issued().WithPassword(Password, Salt);

        Then("I expect a hash that does not hold the password");
        transfer.PasswordHash.Should().NotBeNullOrEmpty().And.NotContain(Password);
    }

    [Fact(DisplayName = "Verify should keep the verification when the password matches")]
    public void Test5()
    {
        Given("a code with a password and one wrong try");
        var transfer = Issued().WithPassword(Password, Salt).Verify("wrong", Verification).Transfer;

        When("I verify with the right password");
        var attempt = transfer.Verify(Password, Verification);

        Then("I expect it to succeed and keep the verification");
        attempt.Succeeded.Should().BeTrue();
        attempt.Transfer.Verification.Should().Be(Verification);
        attempt.Transfer.FailedTries.Should().Be(0);
    }

    [Fact(DisplayName = "Verify should count a wrong password and keep no verification")]
    public void Test6()
    {
        When("I verify with a wrong password");
        var attempt = Issued().WithPassword(Password, Salt).Verify("wrong", Verification);

        Then("I expect it to fail and count the try");
        attempt.Succeeded.Should().BeFalse();
        attempt.Transfer.FailedTries.Should().Be(1);
        attempt.Transfer.Verification.Should().BeNull();
    }

    [Fact(DisplayName = "Verify should refuse a code with no password")]
    public void Test7()
    {
        When("I verify a code with no password");
        var verify = () => Issued().Verify(Password, Verification);

        Then("I expect a missing password error");
        verify.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.TransferPasswordMissing);
    }

    [Fact(DisplayName = "Verify should lock the code after five wrong passwords, even for the right one")]
    public void Test8()
    {
        Given("a code with five wrong tries");
        var transfer = Issued().WithPassword(Password, Salt);
        for (var tries = 0; tries < DataTransfer.MaxFailedTries; tries++)
        {
            transfer = transfer.Verify("wrong", Verification).Transfer;
        }

        When("I verify with the right password");
        var verify = () => transfer.Verify(Password, Verification);

        Then("I expect a locked error");
        transfer.IsLocked.Should().BeTrue();
        verify.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.TransferLocked);
    }

    [Fact(DisplayName = "WithPassword should unlock the code and drop its verification")]
    public void Test9()
    {
        Given("a verified code");
        var transfer = Verified();

        When("I set the password again");
        var reset = transfer.WithPassword(Password, Salt);

        Then("I expect no verification and no failed tries");
        reset.Verification.Should().BeNull();
        reset.FailedTries.Should().Be(0);
    }

    [Theory(DisplayName = "IsVerifiedAt should ")]
    [InlineData("hold for thirty minutes after the verify", 30, true)]
    [InlineData("end after thirty minutes", 31, false)]
    public void Test10(string _, int minutesLater, bool expected)
    {
        When("I check the verification later");
        var verified = Verified().IsVerifiedAt(Now.AddMinutes(minutesLater));

        Then("I expect whether it still holds");
        verified.Should().Be(expected);
    }

    [Fact(DisplayName = "IsVerifiedAt should be false for a code that was never verified")]
    public void Test11()
    {
        When("I check a code that was never verified");
        var verified = Issued().IsVerifiedAt(Now);

        Then("I expect false");
        verified.Should().BeFalse();
    }

    [Fact(DisplayName = "Completing should give the verification for its token and uuid")]
    public void Test12()
    {
        When("I complete with the token and uuid of the verify");
        var verification = Verified().Completing("token-1", Verification.Uuid.Value, Now.AddMinutes(5));

        Then("I expect the verification");
        verification.Should().Be(Verification);
    }

    [Theory(DisplayName = "Completing should refuse ")]
    [InlineData("another token", "token-2", "11111111222233334444555555555555")]
    [InlineData("another uuid", "token-1", "a1b2c3d4e5f60718293a4b5c6d7e8f90")]
    [InlineData("a missing token", null, "11111111222233334444555555555555")]
    public void Test13(string _, string? token, string uuid)
    {
        When("I complete with a token and uuid that do not match");
        var complete = () => Verified().Completing(token, uuid, Now);

        Then("I expect an invalid token error");
        complete.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.TransferTokenInvalid);
    }

    [Fact(DisplayName = "Completing should refuse a code that was never verified")]
    public void Test14()
    {
        When("I complete a code that was never verified");
        var complete = () => Issued().Completing("token-1", Verification.Uuid.Value, Now);

        Then("I expect an invalid token error");
        complete.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.TransferTokenInvalid);
    }

    [Fact(DisplayName = "Completing should refuse a verify older than thirty minutes")]
    public void Test15()
    {
        When("I complete an hour after the verify");
        var complete = () => Verified().Completing("token-1", Verification.Uuid.Value, Now.AddHours(1));

        Then("I expect an expired error");
        complete.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.TransferExpired);
    }

    [Fact(DisplayName = "Reissued should give a new code with no password, and keep the version it was loaded at")]
    public void Test16()
    {
        Given("a code with a password and a wrong try, loaded at version 4");
        var transfer = DataTransfer.Reconstitute(AccountNumber.From(3), "OLDCODE00000", Now.AddDays(-1), "hash", 1, null, 4);

        When("I issue it again");
        var reissued = transfer.Reissued(Seed, Now);

        Then("I expect a fresh code at version 4");
        reissued.Should().Be(DataTransfer.Reconstitute(AccountNumber.From(3), "DCBAFEHGJKLM", Now, null, 0, null, 4));
    }

    #region Helpers

    private static DataTransfer Issued() => DataTransfer.Issue(AccountNumber.From(3), Seed, Now);

    private static DataTransfer Verified() => Issued().WithPassword(Password, Salt).Verify(Password, Verification).Transfer;

    #endregion
}
