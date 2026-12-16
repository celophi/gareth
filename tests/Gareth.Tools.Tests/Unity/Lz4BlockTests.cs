using System.Text;
using Gareth.Tools.Unity;

namespace Gareth.Tools.Tests.Unity;

public class Lz4BlockTests
{
    [Theory(DisplayName = "Lz4 block should decompress when it ")]
    [InlineData("holds only literals", "50" + "68656c6c6f", "hello")]
    [InlineData("repeats earlier bytes without overlapping", "40" + "61626364" + "0400" + "10" + "21", "abcdabcd!")]
    [InlineData("repeats bytes it is still writing", "35" + "616263" + "0300" + "20" + "213f", "abcabcabcabc!?")]
    public void Test1(string _, string block, string expected)
    {
        Given("a compressed block");
        var source = Convert.FromHexString(block);

        When("I decompress it");
        var output = Lz4Block.Decompress(source, expected.Length);

        Then("I expect the original text");
        Encoding.ASCII.GetString(output).Should().Be(expected);
    }

    [Fact(DisplayName = "Lz4 block should add up every length byte when a length does not fit in its token")]
    public void Test2()
    {
        Given("one literal, repeated 15 + 255 + 0 + 4 more times");
        var source = Convert.FromHexString("1f" + "61" + "0100" + "ff00" + "00");

        When("I decompress it");
        var output = Lz4Block.Decompress(source, 275);

        Then("I expect 275 copies");
        output.Should().HaveCount(275).And.OnlyContain(value => value == (byte)'a');
    }

    [Theory(DisplayName = "Lz4 block should be refused as damaged when it ")]
    [InlineData("is shorter than its header says", "5068656c6c6f", 6)]
    [InlineData("is longer than its header says", "5068656c6c6f", 4)]
    [InlineData("ends in the middle of its literals", "5068656c", 5)]
    [InlineData("ends in the middle of a length", "f0ff", 300)]
    [InlineData("copies from before its start", "10610500", 5)]
    [InlineData("copies from distance zero", "10610000", 5)]
    public void Test3(string _, string block, int length)
    {
        Given("a damaged block");
        var source = Convert.FromHexString(block);

        When("I decompress it");
        var act = () => Lz4Block.Decompress(source, length);

        Then("I expect it to be refused");
        act.Should().Throw<InvalidDataException>().WithMessage("The LZ4 block*");
    }
}
