using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class NoInheritanceAnalyzerTests
{
    private readonly NoInheritanceAnalyzer _analyzer = new();

    [Theory(DisplayName = "No inheritance analyzer should report the base type when a type in the same project ")]
    [InlineData("is a class that inherits from a class",
        "public class Book { } public sealed class Novel : Book { }",
        "'Novel' must not inherit from 'Book'. Share code by composition instead: give 'Novel' a 'Book', or move the shared part to a type of its own.")]
    [InlineData("is a class that inherits from an abstract class",
        "public abstract class Book { } public sealed class Novel : Book { }",
        "'Novel' must not inherit from 'Book'. Share code by composition instead: give 'Novel' a 'Book', or move the shared part to a type of its own.")]
    [InlineData("is a record that inherits from a record",
        "public record Book; public sealed record Novel : Book;",
        "'Novel' must not inherit from 'Book'. Share code by composition instead: give 'Novel' a 'Book', or move the shared part to a type of its own.")]
    [InlineData("is a positional record that passes its parameters to its base",
        "public record Book(string Title); public sealed record Novel(string Title) : Book(Title);",
        "'Novel' must not inherit from 'Book'. Share code by composition instead: give 'Novel' a 'Book', or move the shared part to a type of its own.")]
    [InlineData("inherits from a generic class",
        "public class Shelf<TItem> { } public sealed class BookShelf : Shelf<string> { }",
        "'BookShelf' must not inherit from 'Shelf'. Share code by composition instead: give 'BookShelf' a 'Shelf', or move the shared part to a type of its own.")]
    [InlineData("inherits from a class and implements an interface",
        "public class Book { } public sealed class Novel : Book, System.IDisposable { public void Dispose() { } }",
        "'Novel' must not inherit from 'Book'. Share code by composition instead: give 'Novel' a 'Book', or move the shared part to a type of its own.")]
    [InlineData("is nested in its base class",
        "public class Book { private sealed class Novel : Book { } }",
        "'Novel' must not inherit from 'Book'. Share code by composition instead: give 'Novel' a 'Book', or move the shared part to a type of its own.")]
    [InlineData("inherits from one of our own exceptions",
        "public class BookException : System.Exception { } public sealed class BookMissingException : BookException { }",
        "'BookMissingException' must not inherit from 'BookException'. Share code by composition instead: give 'BookMissingException' a 'BookException', or move the shared part to a type of its own.")]
    public async Task Test1(string _, string declarations, string expectedMessage)
    {
        Given("a file with the types");
        var source = $$"""
            namespace Library;

            {{declarations}}
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Book.cs");

        Then("I expect the base type to be reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(expectedMessage);
    }

    [Fact(DisplayName = "No inheritance analyzer should report the base type when it is declared in another of our own projects")]
    public async Task Test2()
    {
        Given("a class in a project named 'Library.Domain'");
        var externalSource = """
            namespace Library.Domain;

            public class Book { }
            """;

        Given("a class in the project 'Library' that inherits from it");
        var source = """
            namespace Library;

            public sealed class Novel : Library.Domain.Book { }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, "Novel.cs", externalSource: externalSource, externalAssemblyName: "Library.Domain");

        Then("I expect the base type to be reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            "'Novel' must not inherit from 'Book'. Share code by composition instead: give 'Novel' a 'Book', or move the shared part to a type of its own.");
    }

    [Fact(DisplayName = "No inheritance analyzer should report an error at the base type with a link to the rule when a class inherits from our own class")]
    public async Task Test3()
    {
        Given("a class that inherits from another of our classes");
        var source = """
            namespace Library;

            public class Book { }

            public sealed class Novel : Book { }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Book.cs");

        Then("I expect a single error for rule BSP0008");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0008");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);

        Then("I expect it to be at the base type");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("Book");

        Then("I expect it to link to the rule's documentation");
        diagnostic.Descriptor.HelpLinkUri.Should().Be(
            "https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0008");
    }

    [Theory(DisplayName = "No inheritance analyzer should not report a type when the type ")]
    [InlineData("has no base type", "public class Book { }")]
    [InlineData("is a record with no base type", "public sealed record Book(string Title);")]
    [InlineData("inherits from a framework exception", "public sealed class BookMissingException : System.Exception { }")]
    [InlineData("inherits from a framework attribute", "public sealed class TitleAttribute : System.Attribute { }")]
    [InlineData("inherits from a generic framework class", "public sealed class Titles : System.Collections.ObjectModel.Collection<string> { }")]
    [InlineData("only implements our own interface", "public interface IBook { } public sealed class Book : IBook { }")]
    [InlineData("is a record that only implements our own interface", "public interface IBook { } public sealed record Book(string Title) : IBook;")]
    [InlineData("is a struct that implements our own interface", "public interface IBook { } public struct Book : IBook { }")]
    [InlineData("is an interface that extends our own interface", "public interface IBook { } public interface INovel : IBook { }")]
    public async Task Test4(string _, string declarations)
    {
        Given("a file with the type");
        var source = $$"""
            namespace Library;

            {{declarations}}
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Book.cs");

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "No inheritance analyzer should not report a type when its base type comes from a library that isn't ours")]
    public async Task Test5()
    {
        Given("a class in a library named 'External'");
        var externalSource = """
            namespace External;

            public class Book { }
            """;

        Given("a class in the project 'Library' that inherits from it");
        var source = """
            namespace Library;

            public sealed class Novel : External.Book { }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Novel.cs", externalSource: externalSource);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "No inheritance analyzer should not report generated code when the generated file ")]
    [InlineData("starts with an auto-generated comment", "// <auto-generated/>", "Book.cs")]
    [InlineData("has a .g.cs extension", "", "Book.g.cs")]
    public async Task Test6(string _, string header, string filePath)
    {
        Given("a generated file with a class that inherits from another of our classes");
        var source = $$"""
            {{header}}
            namespace Library;

            public class Book { }

            public sealed class Novel : Book { }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, filePath);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }
}
