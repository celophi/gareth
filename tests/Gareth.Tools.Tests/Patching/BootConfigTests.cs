using System.Text;
using Gareth.Tools.Patching;

namespace Gareth.Tools.Tests.Patching;

public class BootConfigTests
{
    private static readonly byte[] Original = Encoding.UTF8.GetBytes("wait-for-native-debugger=0\nhdr-display-enabled=0\nbuildDate=638162893252741220");

    [Fact(DisplayName = "Boot config should read the build date when the file has one")]
    public void Test1()
    {
        When("I read the build date");
        var buildDate = BootConfig.BuildDateOf(Original);

        Then("I expect the number after buildDate=");
        buildDate.Should().Be(638162893252741220);
    }

    [Theory(DisplayName = "Boot config should refuse to read the build date when ")]
    [InlineData("there is none", "wait-for-native-debugger=0", "has no buildDate")]
    [InlineData("it is not a number", "buildDate=soon", "is not a number")]
    public void Test2(string _, string content, string expectedMessage)
    {
        When("I read the build date");
        var read = () => BootConfig.BuildDateOf(Encoding.UTF8.GetBytes(content));

        Then("I expect a patch error that says what is wrong");
        read.Should().Throw<OperatorException>().WithMessage($"*{expectedMessage}*");
    }

    [Fact(DisplayName = "Boot config should change only the build date line when it sets the build date")]
    public void Test3()
    {
        When("I set a new build date");
        var updated = Encoding.UTF8.GetString(BootConfig.WithBuildDate(Original, 42));

        Then("I expect every other line kept, in order");
        updated.Should().Be("wait-for-native-debugger=0\nhdr-display-enabled=0\nbuildDate=42");
    }

    [Fact(DisplayName = "Boot config should give a new build date for patched metadata")]
    public void Test4()
    {
        Given("a patched metadata file");
        var first = Encoding.UTF8.GetBytes("http://10.0.0.2:8899");

        When("I work out its build date");
        var firstDate = BootConfig.BuildDateFor(638162893252741220, first);

        Then("I expect it to differ from the original");
        firstDate.Should().BeGreaterThan(638162893252741220);
    }

    [Fact(DisplayName = "Boot config should give the same build date for the same metadata, so builds stay reproducible")]
    public void Test5()
    {
        Given("a patched metadata file whose build date was worked out");
        var first = Encoding.UTF8.GetBytes("http://10.0.0.2:8899");
        var firstDate = BootConfig.BuildDateFor(638162893252741220, first);

        When("I work out its build date again");
        var again = BootConfig.BuildDateFor(638162893252741220, first);

        Then("I expect it to repeat");
        again.Should().Be(firstDate);
    }

    [Fact(DisplayName = "Boot config should give a different build date for different patched metadata")]
    public void Test6()
    {
        Given("two different patched metadata files, the first one's build date worked out");
        var first = Encoding.UTF8.GetBytes("http://10.0.0.2:8899");
        var second = Encoding.UTF8.GetBytes("http://10.0.0.3:8899");
        var firstDate = BootConfig.BuildDateFor(638162893252741220, first);

        When("I work out the second one's build date");
        var secondDate = BootConfig.BuildDateFor(638162893252741220, second);

        Then("I expect it to differ from the original and from the first");
        secondDate.Should().BeGreaterThan(638162893252741220).And.NotBe(firstDate);
    }
}
