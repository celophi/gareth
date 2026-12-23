using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class SingleWhenActionAnalyzerTests
{
    private const string SecondCall =
        "A When step calls the code under test once. Move the calls before this one into Given steps, or split the test.";

    private const string Loop =
        "A When step can't loop. Make the earlier calls in a Given step, and the call under test once in the When step.";

    private readonly SingleWhenActionAnalyzer _analyzer = new();

    [Theory(DisplayName = "Single When action analyzer should report a When step that ")]
    [InlineData("makes two calls in a synchronous test", "public void Test1()", "_library.Lend(1); var count = _library.Lend(2);", new[] { SecondCall })]
    [InlineData("makes three calls in a synchronous test", "public void Test1()", "_library.Lend(1); _library.Lend(2); _library.Lend(3);", new[] { SecondCall, SecondCall })]
    [InlineData("awaits two calls in an asynchronous test", "public async Task Test1()", "await _library.LendAsync(1); var second = await _library.LendAsync(2);", new[] { SecondCall })]
    [InlineData("calls once and keeps a lambda to call again", "public void Test1()", "_library.Lend(0); Action lendTooMany = () => _library.Lend(101);", new[] { SecondCall })]
    [InlineData("loops with for", "public void Test1()", "for (var book = 0; book < 3; book++) { _library.Lend(book); }", new[] { Loop })]
    [InlineData("loops with foreach", "public void Test1()", "foreach (var book in new[] { 1, 2 }) { _library.Lend(book); }", new[] { Loop })]
    [InlineData("loops with while", "public void Test1()", "while (_library.Count < 3) { _library.Lend(1); }", new[] { Loop })]
    [InlineData("loops with do", "public void Test1()", "do { _library.Lend(1); } while (_library.Count < 3);", new[] { Loop })]
    [InlineData("assigns two awaited calls in an asynchronous test", "public async Task Test1()", "_count = await _library.LendAsync(1); _count = await _library.LendAsync(2);", new[] { SecondCall })]
    public async Task Test1(string _, string signature, string whenCode, string[] expectedMessages)
    {
        Given("a test whose When step does that");
        var source = TestClass(signature, whenCode);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.cs");

        Then("I expect each extra call or loop reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(expectedMessages);
    }

    [Theory(DisplayName = "Single When action analyzer should not report a When step that ")]
    [InlineData("makes one call", "public void Test1()", "var count = _library.Lend(1);")]
    [InlineData("sets a field, then makes one call", "public void Test1()", "_count = 2; _library.Lend(_count);")]
    [InlineData("calls .NET to set up, then makes one call", "public void Test1()", "var books = string.Join(',', new[] { \"a\" }); _library.Lend(books.Length);")]
    [InlineData("builds a request, then awaits one call", "public async Task Test1()", "var request = new List<int>(); request.Add(1); var count = await _library.LendAsync(request.Count);")]
    [InlineData("assigns a field from .NET, then makes one call", "public void Test1()", "_count = Math.Max(1, 2); _library.Lend(_count);")]
    [InlineData("keeps a lambda to call in a Then step", "public void Test1()", "Action lend = () => _library.Lend(101);")]
    [InlineData("awaits one call after a cast", "public async Task Test1()", "var count = (long)await _library.LendAsync(1);")]
    [InlineData("makes one call that might return nothing", "public void Test1()", "var shelf = _library.Find(1)!;")]
    [InlineData("calls once inside parentheses", "public void Test1()", "var count = (_library.Lend(1));")]
    [InlineData("uses nameof, then makes one call", "public void Test1()", "var name = nameof(_library); _library.Lend(name.Length);")]
    public async Task Test2(string _, string signature, string whenCode)
    {
        Given("a test whose When step does that");
        var source = TestClass(signature, whenCode);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Single When action analyzer should not report calls and loops in Given and Then steps")]
    public async Task Test3()
    {
        Given("a test that loops in its Given step and calls twice in its Then step");
        var source = TestClass(
            "public void Test1()",
            "_library.Lend(3);",
            given: "for (var book = 0; book < 2; book++) { _library.Lend(book); }",
            then: "Check(_library.Lend(4)); Check(_library.Lend(5));");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Single When action analyzer should not report a helper method that calls twice")]
    public async Task Test4()
    {
        Given("a method that isn't a test, written in steps, that calls twice");
        var source = TestClass("public void Test1()", "_library.Lend(1);").Replace("[Xunit.Fact]", string.Empty, StringComparison.Ordinal)
            .Replace("_library.Lend(1);", "_library.Lend(1); _library.Lend(2);", StringComparison.Ordinal);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Single When action analyzer should report an error at the extra call that can't be switched off, with a link to the rule")]
    public async Task Test5()
    {
        Given("a test whose When step makes two calls");
        var source = TestClass("public void Test1()", "_library.Lend(1); _library.Lend(2);");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "LibraryTests.cs");

        Then("I expect a single error for rule BSP0014 at the second call, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0014");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("_library.Lend(2);");
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0014");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    private static string TestClass(string signature, string whenCode, string given = "_count = 0;", string then = "Check(_count);") => $$"""
        using System;
        using System.Collections.Generic;
        using System.Threading.Tasks;
        using static Gareth.Testing.Steps;

        public class Library
        {
            public int Count { get; private set; }

            public int Lend(int book) => ++Count + book;

            public int? Find(int book) => book;

            public Task<int> LendAsync(int book) => Task.FromResult(Lend(book));
        }

        public class LibraryTests
        {
            private readonly Library _library = new();
            private int _count;

            [Xunit.Fact]
            {{signature}}
            {
                Given("a library");
                {{given}}
                When("I lend books");
                {{whenCode}}
                Then("I expect them lent");
                {{then}}
            }

            private static void Check(int count) => System.Diagnostics.Debug.Assert(count >= 0);
        }
        """;
}
