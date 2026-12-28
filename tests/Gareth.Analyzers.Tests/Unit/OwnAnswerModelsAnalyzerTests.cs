using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class OwnAnswerModelsAnalyzerTests
{
    private const string LibrarySource = """
        namespace Library.Api.Books
        {
            public sealed record BookViewModel(string Title)
            {
                public static BookViewModel Empty { get; } = new("");
            }

            public sealed record PageViewModel(int Number);

            public sealed record ListResponseViewModel<T>(T[] Entries);

            public static class Shelf
            {
                public static BookViewModel Newest() => BookViewModel.Empty;
            }

            public static class BookLimits
            {
                public const int Most = 10;
            }
        }

        namespace Library.Shared
        {
            public sealed record LoanSummary(int Days);

            public enum LoanKind
            {
                Short,
            }

            public static class LoanRoutes
            {
                public const string All = "/loans";
            }
        }

        namespace Library.Domain
        {
            public sealed record Loan(int Days);
        }
        """;

    private readonly OwnAnswerModelsAnalyzer _analyzer = new();

    [Theory(DisplayName = "Own answer models analyzer should report an API test that ")]
    [InlineData("reads an answer into a view model", "public Task<BookViewModel> ReadAsync() => _response.ReadAsAsync<BookViewModel>();", "ReadAsync", "uses the server's 'BookViewModel'", "Task<BookViewModel>")]
    [InlineData("expects a view model", "public object Expected() => new BookViewModel(\"Mana\");", "Expected", "uses the server's 'BookViewModel'", "BookViewModel")]
    [InlineData("keeps a view model in a field", "private readonly BookViewModel? _book = null;", "_book", "uses the server's 'BookViewModel'", "BookViewModel")]
    [InlineData("expects a view model the server made", "public object Expected() => Shelf.Newest();", "Expected", "uses the server's 'BookViewModel'", "Newest")]
    [InlineData("names a view model by an alias", "public object Expected() => new Aliased(\"Mana\");", "Expected", "uses the server's 'BookViewModel'", "Aliased")]
    [InlineData("puts its own model in the server's generic one", "public object? Read(ListResponseViewModel<TestBook>? books) => books;", "Read", "uses the server's 'ListResponseViewModel'", "ListResponseViewModel<TestBook>")]
    [InlineData("uses a contract the dashboard shares", "public object Expected() => new LoanSummary(3);", "Expected", "uses the server's 'LoanSummary'", "LoanSummary")]
    [InlineData("uses an enum the dashboard shares", "public object Expected() => LoanKind.Short;", "Expected", "uses the server's 'LoanKind'", "LoanKind")]
    [InlineData("reads an answer into a domain type", "public async Task<object> ReadAsync() => await _response.ReadAsAsync<Loan>();", "ReadAsync", "reads an answer into 'Loan'", "ReadAsAsync<Loan>")]
    [InlineData("reads an answer into a list of a domain type", "public async Task<object> ReadAsync() => await _response.ReadAsAsync<Loan[]>();", "ReadAsync", "reads an answer into 'Loan'", "ReadAsAsync<Loan[]>")]
    [InlineData("reads an answer's content into a domain type", "public async Task<object?> ReadAsync() => await _response.Content.ReadFromJsonAsync<Loan>();", "ReadAsync", "reads an answer into 'Loan'", "ReadFromJsonAsync<Loan>")]
    [InlineData("reads an answer into a JSON node", "public async Task<object> ReadAsync() => await _response.ReadAsAsync<JsonNode>();", "ReadAsync", "reads an answer into 'JsonNode'", "ReadAsAsync<JsonNode>")]
    [InlineData("gets a field of raw JSON", "public int Days(JsonElement answer) => answer.GetProperty(\"days\").GetInt32();", "Days", "picks a field out of raw JSON with 'GetProperty'", "GetProperty")]
    [InlineData("tries to get a field of raw JSON", "public bool HasDays(JsonElement answer) => answer.TryGetProperty(\"days\", out _);", "HasDays", "picks a field out of raw JSON with 'TryGetProperty'", "TryGetProperty")]
    public async Task Test1(string _, string member, string memberName, string problem, string reported)
    {
        Given("a specification with that member");
        var source = TestClass("Library.Api.Tests.Behavioral.Books", "BookSpecification", member);

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect the member reported once, with what it does");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"'{memberName}' {problem}. Read the answer into a model of the tests' own, in TestModels, so the test fails when the server's answer changes.");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be(reported);
    }

    [Theory(DisplayName = "Own answer models analyzer should not report an API test that ")]
    [InlineData("reads an answer into its own model", "public Task<TestBook> ReadAsync() => _response.ReadAsAsync<TestBook>();")]
    [InlineData("has a view model of its own", "public object Expected() => new TestPageViewModel(1);")]
    [InlineData("uses the server's constants", "public object Path() => LoanRoutes.All + BookLimits.Most;")]
    [InlineData("sets up a domain type", "public object Stored() => new Loan(3);")]
    [InlineData("compares raw JSON the server only passes on", "public string Text(JsonElement enemy) => enemy.GetRawText();")]
    [InlineData("builds a request from JSON nodes", "public JsonNode? Request() => new JsonObject { [\"days\"] = 3 };")]
    public async Task Test2(string _, string member)
    {
        Given("a specification with that member");
        var source = TestClass("Library.Api.Tests.Behavioral.Books", "BookSpecification", member);

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "Own answer models analyzer should report a view model in ")]
    [InlineData("the shared helpers", "Library.Api.Tests.Common", "TestBooks")]
    [InlineData("a unit test of something else", "Library.Api.Tests.Unit.Books", "ShelfTests")]
    [InlineData("a specification named after the view model", "Library.Api.Tests.Behavioral.Books", "BookViewModelTests")]
    [InlineData("the tests of another project", "Library.Tests.Behavioral.Books", "BookPageSpecification")]
    public async Task Test3(string _, string ns, string className)
    {
        Given("a class of that name and namespace that uses a view model");
        var source = TestClass(ns, className, "public object Expected() => new BookViewModel(\"Mana\");");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect it reported");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture)
            .Should().StartWith("'Expected' uses the server's 'BookViewModel'.");
    }

    [Fact(DisplayName = "Own answer models analyzer should let a unit test named after a view model use that view model and no other")]
    public async Task Test4()
    {
        Given("the unit tests of the book view model, which also use the page view model");
        var source = TestClass(
            "Library.Api.Tests.Unit.Books",
            "BookViewModelTests",
            "public object Book() => BookViewModel.Empty; public object Page() => new PageViewModel(1);");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect only the page view model reported");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture)
            .Should().StartWith("'Page' uses the server's 'PageViewModel'.");
    }

    [Theory(DisplayName = "Own answer models analyzer should report a test model with ")]
    [InlineData("a field of a domain type", "public required Loan Loan { get; init; }", "Loan")]
    [InlineData("a list of a shared enum", "public required System.Collections.Generic.List<LoanKind> Kinds { get; init; }", "LoanKind")]
    public async Task Test5(string _, string member, string used)
    {
        Given("a test model with that field");
        var source = TestClass("Library.Api.Tests.TestModels.Books", "TestLoanViewModel", member);

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect the server's type reported");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture)
            .Should().Contain($"uses the server's '{used}'.");
    }

    [Fact(DisplayName = "Own answer models analyzer should not report a shared contract in the tests of the dashboard, which receives it")]
    public async Task Test6()
    {
        Given("a dashboard test whose mocked server answers a shared contract");
        var source = TestClass("Library.Tests.Behavioral.Books", "LoansPageSpecification", "public object Answer() => new LoanSummary(3);");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Own answer models analyzer should report each type a member uses once")]
    public async Task Test7()
    {
        Given("a test that uses one view model twice and another once");
        var source = TestClass(
            "Library.Api.Tests.Behavioral.Books",
            "BookSpecification",
            "public void Test1() { _ = new BookViewModel(\"Mana\"); _ = new BookViewModel(\"Echoes\"); _ = new PageViewModel(1); }");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect each view model reported once");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Split('.')[0])
            .Should().BeEquivalentTo("'Test1' uses the server's 'BookViewModel'", "'Test1' uses the server's 'PageViewModel'");
    }

    [Fact(DisplayName = "Own answer models analyzer should not report a project without tests")]
    public async Task Test8()
    {
        Given("a class that uses a view model, in a project that references no test framework");
        const string source = """
            using Library.Api.Books;

            namespace Library.Api.Tools
            {
                public class BookPrinter
                {
                    public object Book() => new BookViewModel("Mana");
                }
            }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, "BookPrinter.cs", externalSource: LibrarySource, referenceTestFrameworks: false);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Own answer models analyzer should not report generated code")]
    public async Task Test9()
    {
        Given("a generated specification that uses a view model");
        var source = TestClass("Library.Api.Tests.Behavioral.Books", "BookSpecification", "public object Expected() => new BookViewModel(\"Mana\");");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.g.cs", externalSource: LibrarySource);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Own answer models analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test10()
    {
        Given("a specification that uses a view model");
        var source = TestClass("Library.Api.Tests.Behavioral.Books", "BookSpecification", "public object Expected() => new BookViewModel(\"Mana\");");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect a single error for rule BSP0031, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0031");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0031");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    private Task<IReadOnlyList<Diagnostic>> AnalyzeAsync(string source) =>
        AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs", externalSource: LibrarySource);

    private static string TestClass(string ns, string className, string member) => $$"""
        using System.Net.Http;
        using System.Net.Http.Json;
        using System.Text.Json;
        using System.Text.Json.Nodes;
        using System.Threading.Tasks;
        using Library.Api.Books;
        using Library.Domain;
        using Library.Helping;
        using Library.Shared;
        using Aliased = Library.Api.Books.BookViewModel;

        namespace {{ns}}
        {
            public class {{className}}
            {
                private readonly HttpResponseMessage _response = new();

                {{member}}
            }
        }

        namespace Library.Helping
        {
            public sealed record TestBook(string Title);

            public sealed record TestPageViewModel(int Number);

            public static class Reading
            {
                public static Task<T> ReadAsAsync<T>(this HttpResponseMessage response) => throw new System.NotSupportedException();
            }
        }
        """;
}
