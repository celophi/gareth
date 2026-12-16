using System.Security.Cryptography;
using System.Text;
using Gareth.Tools.MasterData;

namespace Gareth.Tools.Tests.MasterData;

public class MasterDataCipherTests
{
    private static readonly byte[] Password = Encoding.UTF8.GetBytes("a password");

    [Fact(DisplayName = "Master data cipher should give the original data when the password is right")]
    public void Test1()
    {
        Given("encrypted data");
        var encrypted = SyntheticMasterTable.Encrypt(Encoding.UTF8.GetBytes("some master data"), Password);

        When("I decrypt it");
        var plain = MasterDataCipher.Decrypt(encrypted, Password);

        Then("I expect the original data");
        Encoding.UTF8.GetString(plain).Should().Be("some master data");
    }

    [Fact(DisplayName = "Master data cipher should fail when the encrypted data is incomplete")]
    public void Test2()
    {
        Given("encrypted data without its last byte");
        var encrypted = SyntheticMasterTable.Encrypt(Encoding.UTF8.GetBytes("some master data"), Password)[..^1];

        When("I decrypt it");
        var act = () => MasterDataCipher.Decrypt(encrypted, Password);

        Then("I expect it to fail");
        act.Should().Throw<CryptographicException>();
    }

    [Fact(DisplayName = "Master data cipher should refuse data too short to hold a header, a salt and contents")]
    public void Test3()
    {
        Given("32 bytes");
        var encrypted = new byte[32];

        When("I decrypt them");
        var act = () => MasterDataCipher.Decrypt(encrypted, Password);

        Then("I expect them to be refused");
        act.Should().Throw<InvalidDataException>().WithMessage("The encrypted data is too short.");
    }
}
