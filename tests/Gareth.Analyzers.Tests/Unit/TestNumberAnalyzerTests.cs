using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class TestNumberAnalyzerTests
{
    private readonly TestNumberAnalyzer _analyzer = new();

    [Theory(DisplayName = "Test number analyzer should accept tests numbered from one with no gaps, when they are ")]
    [InlineData("in order", "[Fact] public void Test1() { } [Fact] public void Test2() { }")]
    [InlineData("out of order", "[Fact] public void Test2() { } [Fact] public void Test1() { }")]
    [InlineData("split across the parts of a partial class", "[Fact] public void Test1() { } } public partial class BookTests { [Fact] public void Test2() { }")]
    [InlineData("beside helpers with other names", "[Fact] public void Test1() { } public void Arrange() { }")]
    public async Task Test1(string _, string members)
    {
        Given("a test class with those tests");
        var source = TestClass(members);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookTests.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "Test number analyzer should report a test whose name is not a number, such as ")]
    [InlineData("Test")]
    [InlineData("Test01")]
    [InlineData("ShouldLendABook")]
    [InlineData("Test1a")]
    public async Task Test2(string name)
    {
        Given("a test class with one such test");
        var source = TestClass($"[Fact] public void {name}() {{ }}");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookTests.cs");

        Then("I expect the test reported with the name it should have");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            $"Test '{name}' must be named Test followed by its number, such as Test1.");
    }

    [Fact(DisplayName = "Test number analyzer should report each test past a gap, with the number to rename it to")]
    public async Task Test3()
    {
        Given("a test class numbered 1, 3 and 7");
        var source = TestClass("[Fact] public void Test7() { } [Fact] public void Test1() { } [Theory] public void Test3() { }");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookTests.cs");

        Then("I expect the test numbered past the count reported, renamed to the missing number");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            "Test 'Test7' is out of order: the 3 tests of 'BookTests' must be numbered 1 to 3, with no gaps. Rename it Test2.");
    }

    [Fact(DisplayName = "Test number analyzer should report an error at the test's name with a link to the rule")]
    public async Task Test4()
    {
        Given("a test class whose only test is Test2");
        var source = TestClass("[Fact] public void Test2() { }");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookTests.cs");

        Then("I expect a single error for rule BSP0010 at the test's name, linked to its documentation");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0010");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("Test2");
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0010");
    }

    [Fact(DisplayName = "Test number analyzer should ignore a project without a test framework")]
    public async Task Test5()
    {
        Given("a class whose methods would break the rule, in a project without a test framework");
        var source = """
            namespace Library;

            public sealed class BookTests
            {
                public void Test9() { }
            }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookTests.cs", referenceTestFrameworks: false);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    private static string TestClass(string members) => $$"""
        using Xunit;

        namespace Library;

        public partial class BookTests
        {
            {{members}}
        }
        """;
}
