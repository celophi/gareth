using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class CleanMarkupAnalyzerTests
{
    private const string ComponentsSource = """
        namespace Microsoft.AspNetCore.Components
        {
            public readonly struct MarkupString
            {
                public MarkupString(string value) => Value = value;

                public string Value { get; }

                public static explicit operator MarkupString(string value) => new(value);
            }
        }

        namespace Microsoft.AspNetCore.Components.Rendering
        {
            public sealed class RenderTreeBuilder
            {
                public void AddContent(int sequence, string text)
                {
                }

                public void AddMarkupContent(int sequence, string markup)
                {
                }
            }
        }
        """;

    private readonly CleanMarkupAnalyzer _analyzer = new();

    [Theory(DisplayName = "Clean markup analyzer should report raw HTML on the notice page made from ")]
    [InlineData("a string, with a cast", "_ = (MarkupString)text;", "text")]
    [InlineData("a string, with a constructor", "_ = new MarkupString(text);", "text")]
    [InlineData("a string, with a constructor that names no type", "MarkupString page = new(text);", "text")]
    [InlineData("a string literal", "_ = (MarkupString)\"<b>\";", "\"<b>\"")]
    [InlineData("cleaned HTML with something added", "_ = (MarkupString)(clean.Value + text);", "clean.Value + text")]
    [InlineData("a variable that holds cleaned HTML", "var html = clean.Value; _ = (MarkupString)html;", "html")]
    [InlineData("a string, in a lambda", "System.Func<string, MarkupString> make = value => (MarkupString)value; _ = make(text);", "value")]
    [InlineData("a string, added to the page directly", "builder.AddMarkupContent(0, text);", "text")]
    public async Task Test1(string _, string code, string reported)
    {
        Given("a notice page with that code");
        var source = PageClass(code);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, externalSource: ComponentsSource, referenceTestFrameworks: false);

        Then("I expect the text reported");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"'{reported}' is shown as raw HTML. Show it as text, inside tags written in the Razor file. Only NoticePage may show raw HTML, from the Value of a CleanHtml.");
    }

    [Theory(DisplayName = "Clean markup analyzer should not report ")]
    [InlineData("cleaned HTML, with a cast", "_ = (MarkupString)clean.Value;", false)]
    [InlineData("cleaned HTML, with a constructor", "_ = new MarkupString(clean.Value);", false)]
    [InlineData("text shown as text", "builder.AddContent(0, text);", false)]
    [InlineData("another conversion", "_ = (object)text;", false)]
    [InlineData("a string in a test project", "_ = (MarkupString)text;", true)]
    public async Task Test2(string _, string code, bool referenceTestFrameworks)
    {
        Given("a notice page with that code");
        var source = PageClass(code);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, externalSource: ComponentsSource, referenceTestFrameworks: referenceTestFrameworks);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "Clean markup analyzer should report cleaned HTML shown by ")]
    [InlineData("another page", "Gareth.Api.Web", "NewsPage")]
    [InlineData("a page of the same name somewhere else", "Gareth.Components.Pages", "NoticePage")]
    public async Task Test3(string _, string ns, string page)
    {
        Given("a page that isn't the game's notice page");
        var source = PageClass("_ = (MarkupString)clean.Value;", ns, page);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, externalSource: ComponentsSource, referenceTestFrameworks: false);

        Then("I expect it reported, though it's cleaned");
        diagnostics.Should().ContainSingle();
    }

    [Fact(DisplayName = "Clean markup analyzer should check the code people write in a Razor file, and not the code Razor makes")]
    public async Task Test4()
    {
        Given("code generated from a .razor file, with the page's own tags and an expression from line 40");
        var source = PageClass(
            """
            builder.AddMarkupContent(0, "<p>From the page</p>");
            #line 40 "Web/NoticePage.razor"
                    _ = (MarkupString)text;
            #line default
            """);

        When("I analyze the generated file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, "NoticePage_razor.g.cs", externalSource: ComponentsSource, referenceTestFrameworks: false);

        Then("I expect only the expression reported, at its line in the .razor file");
        var position = diagnostics.Should().ContainSingle().Which.Location.GetMappedLineSpan();
        position.Path.Should().Be("Web/NoticePage.razor");
        position.StartLinePosition.Line.Should().Be(39);
    }

    [Fact(DisplayName = "Clean markup analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test5()
    {
        Given("a method that shows a string as raw HTML");
        var source = PageClass("_ = (MarkupString)text;");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, externalSource: ComponentsSource, referenceTestFrameworks: false);

        Then("I expect BSP0029 as an error");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0029");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
        diagnostic.Descriptor.HelpLinkUri.Should().EndWith("#bsp0029");
    }

    private static string PageClass(string code, string ns = "Gareth.Api.Web", string page = "NoticePage") =>
        $$"""
        using Microsoft.AspNetCore.Components;
        using Microsoft.AspNetCore.Components.Rendering;

        namespace {{ns}};

        public sealed record CleanHtml(string Value);

        public class {{page}}
        {
            public void Build(RenderTreeBuilder builder, CleanHtml clean, string text)
            {
        {{code}}
            }
        }
        """;
}
