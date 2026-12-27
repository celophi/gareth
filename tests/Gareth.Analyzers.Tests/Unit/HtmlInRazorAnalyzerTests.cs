using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class HtmlInRazorAnalyzerTests
{
    private readonly HtmlInRazorAnalyzer _analyzer = new();

    [Theory(DisplayName = "Html in razor analyzer should report ")]
    [InlineData("a whole page in a constant", "private const string Page = \"<!DOCTYPE html>\";", "Page")]
    [InlineData("a raw string with a tag", "public string Read() => \"\"\"<div class=\"book\">\"\"\";", "Read")]
    [InlineData("a tag that spans the text around a value", "public string Read(string title) => $\"<h1>{title}</h1>\";", "Read")]
    [InlineData("a closing tag appended on its own", "public string Read(string title) => title + \"</p>\";", "Read")]
    [InlineData("a UTF-8 string with a tag", "public System.ReadOnlySpan<byte> Read() => \"<br/>\"u8;", "Read")]
    [InlineData("a response sent as HTML", "public string Type { get; } = \"text/html; charset=utf-8\";", "Type")]
    [InlineData("two tags in one method, once", "public string Read() { var start = \"<main>\"; return start + \"</main>\"; }", "Read")]
    public async Task Test1(string _, string member, string memberName)
    {
        Given("a class with that member");
        var source = $"public class Library {{ {member} }}";

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect the member reported once");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"'{memberName}' writes HTML in a C# string. Write it in a .razor file, which makes the text you put in it " +
            "safe and checks that every tag is closed.");
    }

    [Theory(DisplayName = "Html in razor analyzer should not report ")]
    [InlineData("a placeholder in a help text", "\"backups/gareth-<time>.archive.gz from <path>\"", "Library.cs", false)]
    [InlineData("a named group in a regular expression", "@\"(?<body>.*)(?<p>\\\\d+)\"", "Library.cs", false)]
    [InlineData("a picture in SVG", "\"<svg width='1'><title>a</title><g fill='#fff'><rect/></g></svg>\"", "Library.cs", false)]
    [InlineData("the names of tags", "\"h1, div, br\"", "Library.cs", false)]
    [InlineData("a comparison", "\"a < b && p > c\"", "Library.cs", false)]
    [InlineData("the code made from a Razor file", "\"<p>Text</p>\"", "Library_razor.g.cs", false)]
    [InlineData("HTML in a test project", "\"<p>Text</p>\"", "Library.cs", true)]
    public async Task Test2(string _, string text, string filePath, bool referenceTestFrameworks)
    {
        Given("a class with that text");
        var source = $"public class Library {{ public string Read() => {text}; }}";

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, filePath, referenceTestFrameworks: referenceTestFrameworks);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Html in razor analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test3()
    {
        Given("a class that writes a paragraph");
        const string source = "public class Library { public string Read() => \"<p>Text</p>\"; }";

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect BSP0028 as an error");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0028");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
        diagnostic.Descriptor.HelpLinkUri.Should().EndWith("#bsp0028");
    }
}
