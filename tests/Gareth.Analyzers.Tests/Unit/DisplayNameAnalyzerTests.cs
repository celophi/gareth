using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class DisplayNameAnalyzerTests
{
    private readonly DisplayNameAnalyzer _analyzer = new();

    [Theory(DisplayName = "Display name analyzer should report a fact whose display name ")]
    [InlineData("has no should", "Library lends a book")]
    [InlineData("starts with should", "should lend a book")]
    [InlineData("says nothing after should", "Library should ")]
    [InlineData("runs should into the behavior", "Library shouldlend a book")]
    public async Task Test1(string _, string displayName)
    {
        Given("a fact with that display name");
        var source = TestClass($$"""[Xunit.Fact(DisplayName = "{{displayName}}")] public void Test1() { }""");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.cs");

        Then("I expect the fact reported with its display name");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            $"Test 'Test1' has the display name \"{displayName}\", which must read \"<subject> should <behavior>\".");
    }

    [Fact(DisplayName = "Display name analyzer should report a test without a display name")]
    public async Task Test2()
    {
        Given("a fact without a display name");
        var source = TestClass("[Xunit.Fact] public void Test1() { }");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.cs");

        Then("I expect the fact reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            "Test 'Test1' must have a DisplayName that reads \"<subject> should <behavior>\".");
    }

    [Theory(DisplayName = "Display name analyzer should not report ")]
    [InlineData("a fact that reads subject should behavior", """[Xunit.Fact(DisplayName = "Library should lend a book")] public void Test1() { }""")]
    [InlineData("a fact with criteria after when", """[Xunit.Fact(DisplayName = "Library should refuse a loan when the book is out")] public void Test1() { }""")]
    [InlineData("a theory whose rows finish its behavior", """[Xunit.Theory(DisplayName = "Library should ")] [Xunit.InlineData("lend a book")] public void Test1(string _) { }""")]
    [InlineData("a theory whose rows finish its criteria", """[Xunit.Theory(DisplayName = "Library should lend a book when ")] [Xunit.InlineData("it is on the shelf")] public void Test1(string _) { }""")]
    [InlineData("a method that isn't a test", """public void Lend() { }""")]
    public async Task Test3(string _, string members)
    {
        Given("a test class with that member");
        var source = TestClass(members);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Display name analyzer should report an error at the display name that can't be switched off, with a link to the rule")]
    public async Task Test4()
    {
        Given("a fact whose display name has no should");
        var source = TestClass("""[Xunit.Fact(DisplayName = "Library lends a book")] public void Test1() { }""");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.cs");

        Then("I expect a single error for rule BSP0016 at the display name, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0016");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("DisplayName = \"Library lends a book\"");
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0016");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    [Fact(DisplayName = "Display name analyzer should not report generated code")]
    public async Task Test5()
    {
        Given("a generated fact without a display name");
        var source = TestClass("[Xunit.Fact] public void Test1() { }");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.g.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    private static string TestClass(string members) => $$"""
        public class LibraryTests
        {
            {{members}}
        }
        """;
}
