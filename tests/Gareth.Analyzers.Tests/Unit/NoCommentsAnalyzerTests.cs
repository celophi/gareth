using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public class NoCommentsAnalyzerTests
{
    private readonly NoCommentsAnalyzer _analyzer = new();

    [Theory(DisplayName = "No comments analyzer should report a C# comment at the comment when it is ")]
    [InlineData("a line comment on a line of its own", "    // the books we hold\n    private int _count;", "// the books we hold")]
    [InlineData("a line comment after code", "    private int _count; // the books we hold", "// the books we hold")]
    [InlineData("a block comment", "    private int /* the books we hold */ _count;", "/* the books we hold */")]
    [InlineData("a multi-line block comment", "    /*\n     the books we hold\n    */\n    private int _count;", "/*\n     the books we hold\n    */")]
    [InlineData("an XML documentation comment", "    /// <summary>The books we hold.</summary>\n    private int _count;", "/// <summary>The books we hold.</summary>")]
    [InlineData("a multi-line XML documentation comment", "    /** <summary>The books we hold.</summary> */\n    private int _count;", "/** <summary>The books we hold.</summary> */")]
    [InlineData("a comment after a directive", "#pragma warning disable CS0169 // never read\n    private int _count;", "// never read")]
    [InlineData("an empty line comment", "    //\n    private int _count;", "//")]
    [InlineData("commented-out code", "    private int _count;\n    // private int _total;", "// private int _total;")]
    public async Task Test1(string _, string members, string expectedComment)
    {
        Given("a class with the comment");
        var source = $$"""
            public class Library
            {
            {{members}}
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source);

        Then("I expect a single error for rule BSP0005");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0005");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            "Remove this comment. Say it in the code, with names and types, or in a test or the docs.");

        Then("I expect it to be at the comment");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).TrimEnd().Should().Be(expectedComment);
    }

    [Fact(DisplayName = "No comments analyzer should report each comment separately when a file has several")]
    public async Task Test2()
    {
        Given("a file with a comment block of two lines and a comment in a method");
        var source = """
            public class Library
            {
                // the books we hold,
                // counted when the library opens
                private int _count;

                public void Lend()
                {
                    _count--; // one fewer on the shelf
                }
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source);

        Then("I expect each comment to be reported on its own line");
        diagnostics.Select(diagnostic => diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1)
            .Should().Equal(3, 4, 9);
    }

    [Theory(DisplayName = "No comments analyzer should report a comment in a Razor file at its line in the file when it is ")]
    [InlineData("a Razor comment", "Counter.razor", "<h1>Counter</h1>\n@* the count starts at zero *@\n<p>@count</p>", "@* the count starts at zero *@", 2)]
    [InlineData("a multi-line Razor comment", "Counter.razor", "<h1>Counter</h1>\n@*\n  the count starts at zero\n*@", "@*\n  the count starts at zero\n*@", 2)]
    [InlineData("an HTML comment", "Counter.razor", "<h1>Counter</h1>\n<!-- the count starts at zero -->", "<!-- the count starts at zero -->", 2)]
    [InlineData("a Razor comment in a .cshtml file", "Index.cshtml", "<h1>Home</h1>\n@* the home page *@", "@* the home page *@", 2)]
    public async Task Test3(string _, string fileName, string razor, string expectedComment, int expectedLine)
    {
        Given("a Razor file with the comment");
        var razorFile = new InMemoryAdditionalFile($"Components/Pages/{fileName}", razor);

        When("I analyze the project");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, "public class Library { }", additionalFiles: [razorFile]);

        Then("I expect the comment to be reported in the Razor file");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0005");
        var lineSpan = diagnostic.Location.GetLineSpan();
        lineSpan.Path.Should().Be($"Components/Pages/{fileName}");
        lineSpan.StartLinePosition.Line.Should().Be(expectedLine - 1);

        Then("I expect it to cover the whole comment");
        razor.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length).Should().Be(expectedComment);
    }

    [Fact(DisplayName = "No comments analyzer should report a comment in a Razor @code block at its line in the .razor file")]
    public async Task Test4()
    {
        Given("code generated from a .razor file, whose @code block has a comment");
        var source = """
            // <auto-generated/>
            public partial class Counter
            {
            #line 12 "Components/Pages/Counter.razor"
                // the count starts at zero
                private int _count;
            #line default
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Counter_razor.g.cs");

        Then("I expect the comment to be reported in the .razor file, on line 12");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        var mappedSpan = diagnostic.Location.GetMappedLineSpan();
        mappedSpan.Path.Should().Be("Components/Pages/Counter.razor");
        mappedSpan.StartLinePosition.Line.Should().Be(11);
    }

    [Theory(DisplayName = "No comments analyzer should not report ")]
    [InlineData("comment characters in a string", "Library.cs", """public class Library { private string _url = "https://example.com/*"; }""")]
    [InlineData("comment characters in a raw string", "Library.cs", "public class Library { private string _text = \"\"\"\n    // not a comment\n    \"\"\"; }")]
    [InlineData("directives", "Library.cs", "public class Library\n{\n#region Books\n#pragma warning disable CS0169\n    private int _count;\n#pragma warning restore CS0169\n#endregion\n}")]
    [InlineData("a file whose name ends in .g.cs", "Library.g.cs", "// made by a tool\npublic class Library { }")]
    [InlineData("a file whose name ends in .designer.cs", "Library.designer.cs", "// made by a tool\npublic class Library { }")]
    [InlineData("a file that starts with an auto-generated comment", "Library.cs", "// <auto-generated/>\n// made by a tool\npublic class Library { }")]
    [InlineData("a file that starts with an autogenerated comment", "Library.cs", "// <autogenerated />\n// made by a tool\npublic class Library { }")]
    [InlineData("a comment the Razor compiler generates outside the mapped code", "Counter_razor.g.cs", "// <auto-generated/>\npublic partial class Counter\n{\n#line 12 \"Components/Pages/Counter.razor\"\n    private int _count;\n#line default\n    // generated by Razor\n#line hidden\n    // generated by Razor\n}")]
    public async Task Test5(string _, string filePath, string source)
    {
        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, filePath);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "No comments analyzer should not report a file that isn't C# or Razor when it is ")]
    [InlineData("an HTML file", "wwwroot/index.html", "<!-- the home page -->")]
    [InlineData("a JSON file", "appsettings.json", "{ /* settings */ }")]
    [InlineData("a Markdown file", "README.md", "<!-- a note -->")]
    public async Task Test6(string _, string filePath, string text)
    {
        Given("an additional file with a comment");
        var additionalFile = new InMemoryAdditionalFile(filePath, text);

        When("I analyze the project");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, "public class Library { }", additionalFiles: [additionalFile]);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "No comments analyzer should not report text in a Razor file that only looks like a comment")]
    public async Task Test7()
    {
        Given("a Razor file with an escaped @ before an asterisk");
        var razorFile = new InMemoryAdditionalFile("Components/Pages/Counter.razor", "<p>Email us at books@@*.example.com *@</p>");

        When("I analyze the project");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, "public class Library { }", additionalFiles: [razorFile]);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "No comments analyzer should link its errors to the rule's documentation")]
    public async Task Test8()
    {
        Given("a file with a comment");
        var source = "// the library\npublic class Library { }";

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source);

        Then("I expect the error to link to the rule's documentation");
        diagnostics.Should().ContainSingle().Which.Descriptor.HelpLinkUri.Should().Be(
            "https://github.com/celophi/blazor-startup-project/blob/main/docs/analyzers/BSP0005.md");
    }
}
