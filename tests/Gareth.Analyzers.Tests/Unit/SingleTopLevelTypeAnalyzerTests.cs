using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public class SingleTopLevelTypeAnalyzerTests
{
    private readonly SingleTopLevelTypeAnalyzer _analyzer = new();

    [Theory(DisplayName = "Single top level type analyzer should report the second type when a file has two top-level ")]
    [InlineData("classes", "public class Book { }", "public class Author { }",
        "File 'Book.cs' already contains the top-level type 'Book'. Move 'Author' to a file of its own.")]
    [InlineData("records", "public record Book(string Title);", "public record Author(string Name);",
        "File 'Book.cs' already contains the top-level type 'Book'. Move 'Author' to a file of its own.")]
    [InlineData("structs", "public struct Book { }", "public struct Author { }",
        "File 'Book.cs' already contains the top-level type 'Book'. Move 'Author' to a file of its own.")]
    [InlineData("interfaces", "public interface IBook { }", "public interface IAuthor { }",
        "File 'Book.cs' already contains the top-level type 'IBook'. Move 'IAuthor' to a file of its own.")]
    [InlineData("enums", "public enum BookStatus { Available }", "public enum AuthorStatus { Active }",
        "File 'Book.cs' already contains the top-level type 'BookStatus'. Move 'AuthorStatus' to a file of its own.")]
    [InlineData("delegates", "public delegate void BookAdded();", "public delegate void AuthorAdded();",
        "File 'Book.cs' already contains the top-level type 'BookAdded'. Move 'AuthorAdded' to a file of its own.")]
    [InlineData("types of different kinds", "public class Book { }", "public enum BookStatus { Available }",
        "File 'Book.cs' already contains the top-level type 'Book'. Move 'BookStatus' to a file of its own.")]
    [InlineData("generic types with the same name", "public class Result { }", "public class Result<T> { }",
        "File 'Book.cs' already contains the top-level type 'Result'. Move 'Result<T>' to a file of its own.")]
    public async Task Test1(string _, string firstType, string secondType, string expectedMessage)
    {
        Given("a file with the two types");
        var source = $$"""
            namespace Library;

            {{firstType}}

            {{secondType}}
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Book.cs");

        Then("I expect the second type to be reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(expectedMessage);
    }

    [Fact(DisplayName = "Single top level type analyzer should report every top-level type after the first")]
    public async Task Test2()
    {
        Given("a file with three top-level types, in two namespaces");
        var source = """
            namespace Library.Books
            {
                public class Book { }

                public class Author { }
            }

            namespace Library.Loans
            {
                public class Loan { }
            }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Book.cs");

        Then("I expect the second and third types to be reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            "File 'Book.cs' already contains the top-level type 'Book'. Move 'Author' to a file of its own.",
            "File 'Book.cs' already contains the top-level type 'Book'. Move 'Loan' to a file of its own.");
    }

    [Fact(DisplayName = "Single top level type analyzer should report an error at the type name with a link to the rule")]
    public async Task Test3()
    {
        Given("a file with two top-level types");
        var source = """
            namespace Library;

            public class Book { }

            public class Author { }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Book.cs");

        Then("I expect a single error for rule BSP0002");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0002");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);

        Then("I expect it to be at the second type's name");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("Author");

        Then("I expect it to link to the rule's documentation");
        diagnostic.Descriptor.HelpLinkUri.Should().Be(
            "https://github.com/celophi/blazor-startup-project/blob/main/docs/analyzers/BSP0002.md");
    }

    [Theory(DisplayName = "Single top level type analyzer should not report a file when the file has ")]
    [InlineData("no types", "namespace Library;")]
    [InlineData("one type", "namespace Library; public class Book { }")]
    [InlineData("one type outside a namespace", "public class Book { }")]
    [InlineData("one type in a block namespace", "namespace Library { public class Book { } }")]
    [InlineData("one type with nested types", "namespace Library; public class Book { public enum Status { Available } private class Cover { } }")]
    [InlineData("one type and file-local types", "namespace Library; public class Book { } file class Cover { } file record Page(int Number);")]
    [InlineData("two parts of one partial type", "namespace Library; public partial class Book { } public partial class Book { }")]
    public async Task Test4(string _, string source)
    {
        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Book.cs");

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Single top level type analyzer should not report a file when the file has top-level statements and one type")]
    public async Task Test5()
    {
        Given("a program with top-level statements and one type");
        var source = """
            System.Console.WriteLine(new Book().Title);

            public class Book
            {
                public string Title => "Fantastic Mr Fox";
            }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Program.cs", outputKind: OutputKind.ConsoleApplication);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "Single top level type analyzer should not report generated code when the generated file ")]
    [InlineData("starts with an auto-generated comment", "// <auto-generated/>", "Book.cs")]
    [InlineData("has a .g.cs extension", "", "Book.g.cs")]
    public async Task Test6(string _, string header, string filePath)
    {
        Given("a generated file with two top-level types");
        var source = $$"""
            {{header}}
            namespace Library;

            public class Book { }

            public class Author { }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, filePath);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }
}
