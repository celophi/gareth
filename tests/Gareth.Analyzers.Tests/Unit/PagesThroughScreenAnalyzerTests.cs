using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class PagesThroughScreenAnalyzerTests
{
    private const string BunitSource = """
        namespace AngleSharp.Dom
        {
            public interface INode
            {
                string TextContent { get; }
            }

            public interface IElement : INode
            {
                string Id { get; }

                string ClassName { get; }

                string GetAttribute(string name);

                IElement QuerySelector(string selectors);

                IElement[] GetElementsByClassName(string classNames);
            }
        }

        namespace AngleSharp.Html.Parser
        {
            public class HtmlParser
            {
            }
        }

        namespace Bunit
        {
            public interface IRenderedComponent<out TPage>
            {
                TPage Instance { get; }

                string Markup { get; }

                AngleSharp.Dom.INode[] Nodes { get; }
            }

            public class BunitContext
            {
                public string Services => string.Empty;

                public IRenderedComponent<TPage> Render<TPage>() => throw new System.NotSupportedException();
            }

            public static class Extensions
            {
                public static AngleSharp.Dom.IElement Find<TPage>(this IRenderedComponent<TPage> page, string cssSelector) => throw new System.NotSupportedException();

                public static System.Threading.Tasks.Task<AngleSharp.Dom.IElement> WaitForElementAsync(this BunitContext context, string cssSelector) => throw new System.NotSupportedException();

                public static void Click(this AngleSharp.Dom.IElement element)
                {
                }
            }
        }
        """;

    private readonly PagesThroughScreenAnalyzer _analyzer = new();

    [Theory(DisplayName = "Pages through screen analyzer should report a test with ")]
    [InlineData("a rendered page looked up by CSS selector", "public void Test1() { Render<string>().Find(\".notice\").Click(); }", "Test1", "Render")]
    [InlineData("a rendered page's markup", "public string Test1() => Render<string>().Markup;", "Test1", "Render")]
    [InlineData("a wait for an element", "public void Test1() { _ = this.WaitForElementAsync(\"#title\"); }", "Test1", "WaitForElementAsync")]
    [InlineData("a helper that takes an element", "private static string Read(IElement element) => element.TextContent;", "Read", "IElement")]
    [InlineData("a helper that takes a function of an element", "private static void Check(System.Func<IElement, bool> check) { }", "Check", "IElement")]
    [InlineData("a field with a rendered page", "private readonly IRenderedComponent<string> _page;", "_page", "IRenderedComponent")]
    [InlineData("its own HTML parser", "public void Test1() { _ = new AngleSharp.Html.Parser.HtmlParser(); }", "Test1", "HtmlParser")]
    [InlineData("elements a shared helper hands out", "public void Test1() { var nodes = Library.Tests.Screens.Shared.Nodes; }", "Test1", "Nodes")]
    public async Task Test1(string _, string member, string memberName, string reported)
    {
        Given("a page test class with that member");
        var source = PageClass("Library.Tests.Pages", member);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "PageTests.cs", externalSource: BunitSource, externalAssemblyName: "bunit");

        Then("I expect the member reported once, at its first use of the page's HTML");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"'{memberName}' uses '{reported}', which nobody using the page can. Go through Screen, and find things by what a " +
            "person sees: a heading, a label, a button, a link or a table row.");
    }

    [Theory(DisplayName = "Pages through screen analyzer should report code in a Screens namespace with ")]
    [InlineData("a CSS selector on a page", "public void Press() { Render<string>().Find(\"button\").Click(); }", "Find")]
    [InlineData("a CSS selector on an element", "public IElement Title(IElement page) => page.QuerySelector(\"h1\");", "QuerySelector")]
    [InlineData("a lookup by CSS class", "public IElement[] Badges(IElement page) => page.GetElementsByClassName(\"badge\");", "GetElementsByClassName")]
    [InlineData("an element's CSS class", "public string Look(IElement element) => element.ClassName;", "ClassName")]
    public async Task Test2(string _, string member, string reported)
    {
        Given("a class in a Screens namespace with that member");
        var source = PageClass("Library.Tests.Screens", member);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "PageTests.cs", externalSource: BunitSource, externalAssemblyName: "bunit");

        Then("I expect only the CSS lookup reported");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture).Should().Contain($"uses '{reported}'");
    }

    [Theory(DisplayName = "Pages through screen analyzer should not report ")]
    [InlineData("a test that sets up its page's services", "Library.Tests.Pages", "public string Test1() => Services;", "bunit")]
    [InlineData("a screen that renders a page and presses an element", "Library.Tests.Screens", "public void Press(IElement element) { _ = Render<string>().Nodes; element.Click(); }", "bunit")]
    [InlineData("a screen that reads an element's attribute", "Library.Tests.Screens", "public string Name(IElement element) => element.GetAttribute(\"aria-label\") + element.Id;", "bunit")]
    [InlineData("HTML used in a project without bUnit", "Library.Notices", "public string Read(IElement element) => element.QuerySelector(\"p\").TextContent;", "AngleSharp")]
    public async Task Test3(string _, string ns, string member, string assemblyName)
    {
        Given("such a class");
        var source = PageClass(ns, member);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "PageTests.cs", externalSource: BunitSource, externalAssemblyName: assemblyName);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Pages through screen analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test4()
    {
        Given("a test that reads a page's markup");
        var source = PageClass("Library.Tests.Pages", "public string Test1() => Render<string>().Markup;");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "PageTests.cs", externalSource: BunitSource, externalAssemblyName: "bunit");

        Then("I expect BSP0027 as an error");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0027");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
        diagnostic.Descriptor.HelpLinkUri.Should().EndWith("#bsp0027");
    }

    private static string PageClass(string ns, string member) =>
        $$"""
        using AngleSharp.Dom;
        using Bunit;

        namespace {{ns}}
        {
            public class PageTests : BunitContext
            {
                {{member}}
            }
        }

        namespace Library.Tests.Screens
        {
            public static class Shared
            {
                public static INode[] Nodes => [];
            }
        }
        """;
}
