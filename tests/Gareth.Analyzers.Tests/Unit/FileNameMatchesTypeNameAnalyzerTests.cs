using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public class FileNameMatchesTypeNameAnalyzerTests
{
    private readonly FileNameMatchesTypeNameAnalyzer _analyzer = new();

    [Theory(DisplayName = "File name matches type name analyzer should report the type when ")]
    [InlineData("the file has a different name", "Books.cs", "public class Book { }",
        "Type 'Book' must be in a file named 'Book.cs', not 'Books.cs'. Rename the file to 'Book.cs'.")]
    [InlineData("the file name differs only in case", "book.cs", "public class Book { }",
        "Type 'Book' must be in a file named 'Book.cs', not 'book.cs'. Rename the file to 'Book.cs'.")]
    [InlineData("the type is an interface in a file without the I", "Library.cs", "public interface ILibrary { }",
        "Type 'ILibrary' must be in a file named 'ILibrary.cs', not 'Library.cs'. Rename the file to 'ILibrary.cs'.")]
    [InlineData("the type is an enum", "Status.cs", "public enum BookStatus { Available }",
        "Type 'BookStatus' must be in a file named 'BookStatus.cs', not 'Status.cs'. Rename the file to 'BookStatus.cs'.")]
    [InlineData("the type is a delegate", "Events.cs", "public delegate void BookAdded();",
        "Type 'BookAdded' must be in a file named 'BookAdded.cs', not 'Events.cs'. Rename the file to 'BookAdded.cs'.")]
    [InlineData("the type is generic and the file name has no type parameters", "Result.cs", "public class Result<T> { }",
        "Type 'Result<T>' must be in a file named 'Result{T}.cs', not 'Result.cs'. Rename the file to 'Result{T}.cs'.")]
    [InlineData("the type is generic with two type parameters", "Pair{T}.cs", "public class Pair<TKey, TValue> { }",
        "Type 'Pair<TKey, TValue>' must be in a file named 'Pair{TKey,TValue}.cs', not 'Pair{T}.cs'. Rename the file to 'Pair{TKey,TValue}.cs'.")]
    [InlineData("the type is not partial and the file name has a suffix", "Book.Validation.cs", "public class Book { }",
        "Type 'Book' must be in a file named 'Book.cs', not 'Book.Validation.cs'. Rename the file to 'Book.cs'.")]
    [InlineData("the type is partial and the file name starts with the type name without a dot", "BookValidation.cs", "public partial class Book { }",
        "Type 'Book' must be in a file named 'Book.cs', not 'BookValidation.cs'. Rename the file to 'Book.cs'.")]
    public async Task Test1(string _, string fileName, string type, string expectedMessage)
    {
        Given("a file with the type");
        var source = $$"""
            namespace Library;

            {{type}}
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, fileName);

        Then("I expect the type to be reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(expectedMessage);
    }

    [Fact(DisplayName = "File name matches type name analyzer should report an error at the type name with a link to the rule")]
    public async Task Test2()
    {
        Given("a file whose name doesn't match its type");
        var source = """
            namespace Library;

            public class Book { }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Books.cs");

        Then("I expect a single error for rule BSP0003");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0003");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);

        Then("I expect it to be at the type name");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("Book");

        Then("I expect it to link to the rule's documentation");
        diagnostic.Descriptor.HelpLinkUri.Should().Be(
            "https://github.com/celophi/blazor-startup-project/blob/main/docs/analyzers/BSP0003.md");
    }

    [Theory(DisplayName = "File name matches type name analyzer should not report a file when ")]
    [InlineData("the file is named after its type", "Book.cs", "namespace Library; public class Book { }")]
    [InlineData("the file is named after its record", "Book.cs", "namespace Library; public record Book(string Title);")]
    [InlineData("the file is named after its type outside a namespace", "Book.cs", "public class Book { }")]
    [InlineData("the file is named after its generic type with its type parameters in braces", "Result{T}.cs", "namespace Library; public class Result<T> { }")]
    [InlineData("the file is named after its generic type with two type parameters", "Pair{TKey,TValue}.cs", "namespace Library; public class Pair<TKey, TValue> { }")]
    [InlineData("the file is named after its partial type followed by a dot", "Book.Validation.cs", "namespace Library; public partial class Book { }")]
    [InlineData("the file is the code-behind of a Razor component", "Counter.razor.cs", "namespace Library; public partial class Counter { }")]
    [InlineData("the file is named after its first type and has nested types", "Book.cs", "namespace Library; public class Book { private class Cover { } }")]
    [InlineData("the file has only file-local types", "Helpers.cs", "namespace Library; file class Cover { }")]
    [InlineData("the file has no types", "AssemblyInfo.cs", "[assembly: System.CLSCompliant(false)]")]
    [InlineData("the file is named after its first type and has a second type", "Book.cs", "namespace Library; public class Book { } public class Author { }")]
    public async Task Test3(string _, string fileName, string source)
    {
        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, fileName);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "File name matches type name analyzer should not report a file when the file has only top-level statements")]
    public async Task Test4()
    {
        Given("a program with only top-level statements");
        var source = """System.Console.WriteLine("Hello");""";

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Program.cs", outputKind: OutputKind.ConsoleApplication);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "File name matches type name analyzer should not report generated code when the generated file ")]
    [InlineData("starts with an auto-generated comment", "// <auto-generated/>", "Books.cs")]
    [InlineData("has a .g.cs extension", "", "Books.g.cs")]
    public async Task Test5(string _, string header, string filePath)
    {
        Given("a generated file whose name doesn't match its type");
        var source = $$"""
            {{header}}
            namespace Library;

            public class Book { }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, filePath);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }
}
