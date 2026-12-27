using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class BehavioralMocksAnalyzerTests
{
    private const string LibrarySource = """
        namespace Library.Domain.Books
        {
            public interface IBookService
            {
                int Count { get; }
            }

            public interface IBookRepository
            {
                int Count { get; }
            }
        }

        namespace Library.Domain.Providers
        {
            public interface IShelfProvider
            {
                int Count { get; }
            }

            public class ShelfProvider : IShelfProvider
            {
                public virtual int Count => 0;
            }
        }
        """;

    private readonly BehavioralMocksAnalyzer _analyzer = new();

    [Theory(DisplayName = "Behavioral mocks analyzer should report a behavioral test with ")]
    [InlineData("a field that holds a mocked service", "private readonly Mock<IBookService> _bookServiceMock = new();", "_bookServiceMock", "IBookService", "Mock<IBookService>")]
    [InlineData("a property that holds a mocked repository", "public Mock<IBookRepository> Books { get; } = new();", "Books", "IBookRepository", "Mock<IBookRepository>")]
    [InlineData("a local mock of a repository", "public void Test1() { var books = new Mock<IBookRepository>(); _ = books.Object; }", "Test1", "IBookRepository", "Mock<IBookRepository>")]
    [InlineData("a service mocked through a helper", "public void Test1() { var books = Helpers.Mock<IBookService>(); _ = books.Object; }", "Test1", "IBookService", "Mock<IBookService>")]
    [InlineData("a helper that returns a mocked service", "public void Test1() { _ = Helpers.MockBooks(); }", "Test1", "IBookService", "MockBooks")]
    [InlineData("a service made by Mock.Of", "public void Test1() { _ = Mock.Of<IBookService>(); }", "Test1", "IBookService", "Of<IBookService>")]
    [InlineData("a service made by a mock repository", "public void Test1() { _ = new MockRepository(MockBehavior.Strict).Create<IBookService>(); }", "Test1", "IBookService", "Create<IBookService>")]
    [InlineData("a mock class of our own made from Mock", "private readonly StrictBooksMock _booksMock = new();", "_booksMock", "IBookService", "StrictBooksMock")]
    [InlineData("a mocked provider class instead of its interface", "private readonly Mock<ShelfProvider> _shelfProviderMock = new();", "_shelfProviderMock", "ShelfProvider", "Mock<ShelfProvider>")]
    public async Task Test1(string _, string member, string memberName, string mocked, string reported)
    {
        Given("a specification in a behavioral namespace with that member");
        var source = Specification("Library.Tests.Behavioral.Books", member);

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect the member reported once, with what it mocks");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"'{memberName}' mocks '{mocked}', which isn't a provider. Behavioral tests run our services and repositories for real: mock the provider behind them instead.");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be(reported);
    }

    [Theory(DisplayName = "Behavioral mocks analyzer should not report a behavioral test with ")]
    [InlineData("a mocked provider", "private readonly Mock<IShelfProvider> _shelfProviderMock = new();")]
    [InlineData("a provider mocked through a helper", "public void Test1() { _ = Helpers.Mock<IShelfProvider>(); }")]
    [InlineData("a provider made by Mock.Of", "public void Test1() { _ = Mock.Of<IShelfProvider>(); }")]
    [InlineData("a mocked clock", "private readonly Mock<System.TimeProvider> _timeProviderMock = new();")]
    [InlineData("a helper that mocks any type it is given", "public static Mock<T> MockAny<T>() where T : class => new Mock<T>();")]
    [InlineData("a service it doesn't mock", "public int Count(IBookService books) => books.Count;")]
    public async Task Test2(string _, string member)
    {
        Given("a specification in a behavioral namespace with that member");
        var source = Specification("Library.Tests.Behavioral.Books", member);

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "Behavioral mocks analyzer should not report a mocked repository in ")]
    [InlineData("a unit test", "Library.Tests.Unit.Application")]
    [InlineData("shared helpers of tests that aren't behavioral", "Library.Tests.Common")]
    public async Task Test3(string _, string ns)
    {
        Given("a class in that namespace, in a project without behavioral tests, with a mocked repository");
        var source = Specification(ns, "private readonly Mock<IBookRepository> _bookRepositoryMock = new();");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Behavioral mocks analyzer should report a mocked repository in the shared helpers next to the behavioral tests")]
    public async Task Test4()
    {
        Given("a helper in the Common namespace next to a behavioral namespace, with a mocked repository");
        const string source = """
            using Library.Domain.Books;
            using Moq;

            namespace Library.Tests.Behavioral
            {
                public class BookSpecification
                {
                }
            }

            namespace Library.Tests.Common
            {
                public static class TestBooks
                {
                    public static void SetUpBooks()
                    {
                        _ = new Mock<IBookRepository>().Object;
                    }
                }
            }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect the helper reported");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture)
            .Should().StartWith("'SetUpBooks' mocks 'IBookRepository', which isn't a provider.");
    }

    [Fact(DisplayName = "Behavioral mocks analyzer should report each type a member mocks once")]
    public async Task Test5()
    {
        Given("a test that mocks a repository twice and a service once");
        var source = Specification(
            "Library.Tests.Behavioral.Books",
            "public void Test1() { _ = new Mock<IBookRepository>(); _ = new Mock<IBookRepository>(); _ = new Mock<IBookService>(); }");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect the repository and the service reported once each");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Split(',')[0])
            .Should().BeEquivalentTo("'Test1' mocks 'IBookRepository'", "'Test1' mocks 'IBookService'");
    }

    [Fact(DisplayName = "Behavioral mocks analyzer should not report generated code")]
    public async Task Test6()
    {
        Given("a generated specification with a mocked service");
        var source = Specification("Library.Tests.Behavioral.Books", "private readonly Mock<IBookService> _bookServiceMock = new();");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.g.cs", externalSource: LibrarySource);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Behavioral mocks analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test7()
    {
        Given("a specification with a mocked service");
        var source = Specification("Library.Tests.Behavioral.Books", "private readonly Mock<IBookService> _bookServiceMock = new();");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect a single error for rule BSP0021, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0021");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0021");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    private Task<IReadOnlyList<Diagnostic>> AnalyzeAsync(string source) =>
        AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs", externalSource: LibrarySource);

    private static string Specification(string ns, string member) => $$"""
        using Library.Domain.Books;
        using Library.Domain.Providers;
        using Library.Helping;
        using Moq;

        namespace {{ns}}
        {
            public class BookSpecification
            {
                {{member}}
            }
        }

        namespace Library.Helping
        {
            public class StrictBooksMock : Mock<IBookService>
            {
            }

            public static class Helpers
            {
                public static Mock<T> Mock<T>() where T : class => new();

                public static Mock<IBookService> MockBooks() => new();
            }
        }
        """;
}
