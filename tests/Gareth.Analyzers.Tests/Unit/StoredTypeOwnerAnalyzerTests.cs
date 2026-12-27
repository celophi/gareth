using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class StoredTypeOwnerAnalyzerTests
{
    private const string DatabaseSource = """
        namespace Library.Infrastructure.Providers.Database
        {
            public sealed class BsonIdAttribute : System.Attribute
            {
            }

            public sealed record PageDataModel(int Number);

            public sealed record BookDataModel
            {
                [BsonId]
                public string Id { get; init; } = string.Empty;

                public PageDataModel[] Pages { get; init; } = [];
            }

            public interface IDatabaseProvider
            {
                System.Threading.Tasks.Task<BookDataModel?> GetBookAsync(string id);

                System.Threading.Tasks.Task SaveBooksAsync(BookDataModel[] books);

                System.Threading.Tasks.Task<int> CountAsync();
            }
        }
        """;

    private const string DomainSource = """
        namespace Library.Domain
        {
            public sealed record Book(string Id);

            public sealed record StoredBook(string Id);

            public sealed record Shelf(string Name);
        }
        """;

    private const string RepositorySource = """
        namespace Library.Infrastructure.Repositories
        {
            using Library.Infrastructure.Providers.Database;

            public sealed class BookRepository(IDatabaseProvider database)
            {
                public async System.Threading.Tasks.Task<int> CountPagesAsync(string id) =>
                    BookMapping.PagesOf((await database.GetBookAsync(id))!).Length;
            }

            public static class BookMapping
            {
                public static PageDataModel[] PagesOf(BookDataModel book) => book.Pages;
            }
        }
        """;

    private readonly StoredTypeOwnerAnalyzer _analyzer = new();

    [Theory(DisplayName = "Stored type owner analyzer should report both classes when a stored type is also used by ")]
    [InlineData("a service that loads it without naming it", "public sealed class Transfer(IDatabaseProvider database) { public async System.Threading.Tasks.Task<bool> HasAsync(string id) => await database.GetBookAsync(id) is not null; }", "GetBookAsync")]
    [InlineData("a service that saves several", "public sealed class Transfer(IDatabaseProvider database) { public System.Threading.Tasks.Task SaveAsync(Library.Domain.Book book) => database.SaveBooksAsync([]); }", "SaveBooksAsync")]
    [InlineData("a service that makes one", "public sealed class Transfer { public object Make() => new BookDataModel(); }", "BookDataModel")]
    [InlineData("a service that keeps a list of them", "public sealed class Transfer { public System.Collections.Generic.List<BookDataModel> Books { get; } = []; }", "List<BookDataModel>")]
    [InlineData("a class inside a service", "public sealed class Transfer { private sealed class Copy { public BookDataModel? Book { get; set; } } }", "BookDataModel")]
    [InlineData("a static class that loads it", "public static class Transfer { public static object Load(IDatabaseProvider database) => database.GetBookAsync(string.Empty); }", "GetBookAsync")]
    public async Task Test1(string _, string service, string reported)
    {
        Given("a repository that loads books, and that service");
        var source = WithService(service);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect each class reported once, at its first use, naming the other");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().BeEquivalentTo(
            "'BookRepository' uses the stored type 'BookDataModel', which belongs to 'Transfer' too. One class loads and saves it: go through that class instead.",
            "'Transfer' uses the stored type 'BookDataModel', which belongs to 'BookRepository' too. One class loads and saves it: go through that class instead.");
        diagnostics.Select(TextOf).Should().BeEquivalentTo("PagesOf", reported);
    }

    [Theory(DisplayName = "Stored type owner analyzer should not report ")]
    [InlineData("a repository with a static class that converts for it", "")]
    [InlineData("a service that asks the repository", "public sealed class Reader(Library.Infrastructure.Repositories.BookRepository books) { public System.Threading.Tasks.Task<int> CountAsync() => books.CountPagesAsync(string.Empty); }")]
    [InlineData("a service that uses the provider for something else", "public sealed class Counter(IDatabaseProvider database) { public System.Threading.Tasks.Task<int> CountAsync() => database.CountAsync(); }")]
    [InlineData("a service that uses a type inside a stored type", "public sealed class Printer { public int NumberOf(PageDataModel page) => page.Number; }")]
    public async Task Test2(string _, string service)
    {
        Given("a repository that loads books, and that code");
        var source = WithService(service);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Stored type owner analyzer should not report a test project")]
    public async Task Test3()
    {
        Given("a repository, and another class that makes a stored book");
        var source = WithService("public sealed class Transfer { public object Make() => new BookDataModel(); }");

        When("I analyze the file as part of a test project");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Stored type owner analyzer should report the only class that uses a stored type when another project declares the type")]
    public async Task Test4()
    {
        Given("a class in a project above the one with the database");
        const string source = """
            using Library.Infrastructure.Providers.Database;

            public sealed class BookEndpoints
            {
                public object Make() => new BookDataModel();
            }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, referenceTestFrameworks: false, externalSource: DatabaseSource, externalAssemblyName: "Library.Infrastructure");

        Then("I expect the class reported, naming the project the type belongs to");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            "'BookEndpoints' uses the stored type 'BookDataModel', which belongs to 'Library.Infrastructure'. One class loads and saves it: go through that class instead.");
    }

    [Fact(DisplayName = "Stored type owner analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test5()
    {
        Given("a repository, and another class that makes a stored book");
        var source = WithService("public sealed class Transfer { public object Make() => new BookDataModel(); }");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect errors for rule BSP0024, linked to its documentation and not configurable");
        diagnostics.Should().HaveCount(2).And.OnlyContain(diagnostic =>
            diagnostic.Id == "BSP0024"
            && diagnostic.Severity == DiagnosticSeverity.Error
            && diagnostic.Descriptor.HelpLinkUri == "https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0024"
            && diagnostic.Descriptor.CustomTags.Contains(WellKnownDiagnosticTags.NotConfigurable));
    }

    [Theory(DisplayName = "Stored type owner analyzer should report the one class that uses a stored type when it writes ")]
    [InlineData("what it read from a file", "public Task ImportAsync(string json) => database.SaveBooksAsync([Parse(json)]); private static BookDataModel Parse(string json) => new() { Id = json };", "ImportAsync")]
    [InlineData("the document itself, handed over by another method", "public Task ImportAsync(string json) => WriteAsync(new BookDataModel { Id = json }); private Task WriteAsync(BookDataModel book) => database.SaveBooksAsync([book]);", "WriteAsync")]
    [InlineData("from another kind of object", "public Task ImportAsync(Library.Domain.Shelf shelf) => database.SaveBooksAsync([new BookDataModel { Id = shelf.Name }]);", "ImportAsync")]
    [InlineData("inside a lambda", "public Task ImportAsync(string json) => Task.Run(() => database.SaveBooksAsync([new BookDataModel { Id = json }]));", "ImportAsync")]
    [InlineData("through a method it passes on", "public Func<BookDataModel[], Task> Import() => database.SaveBooksAsync;", "Import")]
    [InlineData("from a property", "public Task Import => database.SaveBooksAsync([]);", "SaveBooksAsync")]
    public async Task Test6(string _, string members, string reported)
    {
        Given("a repository, the only class that uses the stored type, that writes it that way");
        var source = WithRepository(members);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect the write reported, saying to make a book first");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"'{reported}' writes the stored type 'BookDataModel' without being given a 'Book'. Turn what you have into a 'Book' first, so its rules apply, and save that.");
        TextOf(diagnostic).Should().Be("SaveBooksAsync");
    }

    [Theory(DisplayName = "Stored type owner analyzer should not report a repository that writes ")]
    [InlineData("a book it's given", "public Task SaveAsync(Library.Domain.Book book) => database.SaveBooksAsync([new BookDataModel { Id = book.Id }]);")]
    [InlineData("several books it's given", "public Task SaveAsync(System.Collections.Generic.IReadOnlyList<Library.Domain.Book> books) => database.SaveBooksAsync([.. books.Select(book => new BookDataModel { Id = book.Id })]);")]
    [InlineData("a domain object whose name says more", "public Task SaveAsync(Library.Domain.StoredBook book) => database.SaveBooksAsync([new BookDataModel { Id = book.Id }]);")]
    public async Task Test7(string _, string members)
    {
        Given("a repository, the only class that uses the stored type, that writes it that way");
        var source = WithRepository(members);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    private static string WithRepository(string members) =>
        $$"""
        {{DatabaseSource}}

        {{DomainSource}}

        namespace Library.Infrastructure.Repositories
        {
            using System;
            using System.Linq;
            using System.Threading.Tasks;
            using Library.Infrastructure.Providers.Database;

            public sealed class BookRepository(IDatabaseProvider database)
            {
                {{members}}
            }
        }
        """;

    private static string WithService(string service) =>
        $$"""
        {{DatabaseSource}}

        {{DomainSource}}

        {{RepositorySource}}

        namespace Library.Infrastructure.Transfers
        {
            using Library.Infrastructure.Providers.Database;

            {{service}}
        }
        """;

    private static string TextOf(Diagnostic diagnostic) =>
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken).ToString(diagnostic.Location.SourceSpan);
}
