using Gareth.Tools.Patching;

namespace Gareth.Tools.Tests.Patching;

public class BytePatcherTests
{
    private static readonly BytePatch Patch = new("ret", 2, "aabb", "ccdd", "Returns.");

    [Fact(DisplayName = "Byte patcher should replace the stock bytes when they are at the offset")]
    public void Test1()
    {
        Given("data with the stock bytes at offset 2");
        byte[] data = [0, 1, 0xaa, 0xbb, 4];

        When("I apply the patch");
        BytePatcher.Apply(data, [Patch], "code");

        Then("I expect the patched bytes there and nothing else changed");
        data.Should().Equal(0, 1, 0xcc, 0xdd, 4);
    }

    [Fact(DisplayName = "Byte patcher should refuse to patch when the stock bytes are not at the offset")]
    public void Test2()
    {
        Given("data with other bytes at offset 2");
        byte[] data = [0, 1, 0xaa, 0xbc, 4];

        When("I apply the patch");
        var apply = () => BytePatcher.Apply(data, [Patch], "code");

        Then("I expect an error that shows what it found");
        apply.Should().Throw<OperatorException>().WithMessage("ret: expected aabb at 0x2 in code, found aabc. Is this the supported APK?");
    }

    [Theory(DisplayName = "Byte patcher should refuse a patch when ")]
    [InlineData("it runs past the end of the data", 4, "aabb", "ccdd", "ret: offset 0x4 is outside code.")]
    [InlineData("its stock and patched bytes differ in length", 0, "aa", "ccdd", "ret: the stock and patched bytes differ in length.")]
    public void Test3(string _, int offset, string stock, string patched, string expectedMessage)
    {
        Given("a patch that cannot apply");
        var patch = new BytePatch("ret", offset, stock, patched, "Returns.");

        When("I apply it");
        var apply = () => BytePatcher.Apply(new byte[5], [patch], "code");

        Then("I expect an error that says why");
        apply.Should().Throw<OperatorException>().WithMessage(expectedMessage);
    }
}
