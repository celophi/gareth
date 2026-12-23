using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class OpenTheoryNameAnalyzerTests
{
    private readonly OpenTheoryNameAnalyzer _analyzer = new();

    [Theory(DisplayName = "Open theory name analyzer should report a theory whose display name ends with ")]
    [InlineData("a full stop", "Library should lend a book.")]
    [InlineData("a word", "Library should lend a book when")]
    public async Task Test1(string _, string displayName)
    {
        Given("a theory with that display name");
        var source = TestClass($$"""[Xunit.Theory(DisplayName = "{{displayName}}")] [Xunit.InlineData("it is on the shelf")] public void Test1(string _) { }""");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.cs");

        Then("I expect the theory reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            "Theory 'Test1' must have a display name that ends with a space, such as \"... when \", so the first argument of each row finishes the sentence.");
    }

    [Theory(DisplayName = "Open theory name analyzer should not report ")]
    [InlineData("a theory whose display name ends with a space", """[Xunit.Theory(DisplayName = "Library should lend a book when ")] [Xunit.InlineData("it is on the shelf")] public void Test1(string _) { }""")]
    [InlineData("a fact whose display name is closed", """[Xunit.Fact(DisplayName = "Library should lend a book")] public void Test1() { }""")]
    [InlineData("a theory without a display name", """[Xunit.Theory] [Xunit.InlineData("it is on the shelf")] public void Test1(string _) { }""")]
    public async Task Test2(string _, string members)
    {
        Given("a test class with that test");
        var source = TestClass(members);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Open theory name analyzer should report an error at the display name that can't be switched off, with a link to the rule")]
    public async Task Test3()
    {
        Given("a theory whose display name is closed");
        var source = TestClass("""[Xunit.Theory(DisplayName = "Library should lend a book")] [Xunit.InlineData("it is on the shelf")] public void Test1(string _) { }""");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.cs");

        Then("I expect a single error for rule BSP0015 at the display name, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0015");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("DisplayName = \"Library should lend a book\"");
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0015");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    [Fact(DisplayName = "Open theory name analyzer should not report generated code")]
    public async Task Test4()
    {
        Given("a generated theory whose display name is closed");
        var source = TestClass("""[Xunit.Theory(DisplayName = "Library should lend a book")] [Xunit.InlineData("it is on the shelf")] public void Test1(string _) { }""");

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
