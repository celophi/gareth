using System.Text;
using Gareth.Tools.Patching;

namespace Gareth.Tools.Tests.Patching;

public class DexHeaderTests
{
    [Fact(DisplayName = "Adler32 should give the published checksum of a known string")]
    public void Test1()
    {
        When("I take the Adler-32 of 'Wikipedia'");
        var checksum = Adler32.Compute(Encoding.ASCII.GetBytes("Wikipedia"));

        Then("I expect 0x11E60398");
        checksum.Should().Be(0x11E60398u);
    }

    [Fact(DisplayName = "Adler32 should reduce its sums when the data is longer than one block")]
    public void Test2()
    {
        Given("a megabyte of 0xff");
        var data = Enumerable.Repeat((byte)0xff, 1 << 20).ToArray();

        When("I take its Adler-32");
        var checksum = Adler32.Compute(data);

        Then("I expect the value computed directly from the definition");
        ulong a = 1, b = 0;
        foreach (var value in data)
        {
            a = (a + value) % 65521;
            b = (b + a) % 65521;
        }

        checksum.Should().Be((uint)((b << 16) | a));
    }

    [Fact(DisplayName = "Dex header should be valid after it is fixed, and invalid once the code changes")]
    public void Test3()
    {
        Given("a dex file whose header was fixed");
        var dex = new byte[0x100];
        Encoding.ASCII.GetBytes("dex\n035\0").CopyTo(dex, 0);
        DexHeader.Fix(dex);
        var validBefore = DexHeader.IsValid(dex);

        When("a byte of its code changes");
        dex[0x90] ^= 1;

        Then("I expect the header to have been valid, and to be invalid now");
        validBefore.Should().BeTrue();
        DexHeader.IsValid(dex).Should().BeFalse();
    }
}
