using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class MockFieldNameAnalyzerTests
{
    private readonly MockFieldNameAnalyzer _analyzer = new();

    [Theory(DisplayName = "Mock field name analyzer should report a field without the Mock suffix that holds ")]
    [InlineData("a mock", "private readonly Moq.Mock<IShelf> _shelf = new();", "_shelf")]
    [InlineData("a mock that may be null", "private Moq.Mock<IShelf>? _shelf;", "_shelf")]
    [InlineData("a mock of a type of our own made from Mock", "private readonly StrictMock _shelf = new();", "_shelf")]
    public async Task Test1(string _, string field, string name)
    {
        Given("a class with that field");
        var source = Specification(field);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs");

        Then("I expect the field reported with the name it should have");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Should().Equal(
            $"Field '{name}' holds a mock. Name it '{name}Mock', so its name ends in Mock.");
    }

    [Theory(DisplayName = "Mock field name analyzer should not report ")]
    [InlineData("a mock field named with the suffix", "private readonly Moq.Mock<IShelf> _shelfMock = new();")]
    [InlineData("a field that holds the mocked object", "private readonly IShelf _shelf = new Moq.Mock<IShelf>().Object;")]
    [InlineData("a property that holds a mock", "private Moq.Mock<IShelf> Shelf { get; } = new();")]
    [InlineData("a local mock", "public void Arrange() { var shelf = new Moq.Mock<IShelf>(); _ = shelf.Object; }")]
    public async Task Test2(string _, string member)
    {
        Given("a class with that member");
        var source = Specification(member);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Mock field name analyzer should report an error at the field's name that can't be switched off, with a link to the rule")]
    public async Task Test3()
    {
        Given("a mock field named _shelf");
        var source = Specification("private readonly Moq.Mock<IShelf> _shelf = new();");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.cs");

        Then("I expect a single error for rule BSP0013 at the field's name, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0013");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be("_shelf");
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0013");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    [Fact(DisplayName = "Mock field name analyzer should not report generated code")]
    public async Task Test4()
    {
        Given("a generated class with a mock field named _shelf");
        var source = Specification("private readonly Moq.Mock<IShelf> _shelf = new();");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookSpecification.g.cs");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Mock field name analyzer should not report a field of a type of our own named Mock")]
    public async Task Test5()
    {
        Given("a field of a class of our own named Mock, not Moq's");
        const string source = """
            namespace Shelves;

            public class Mock<T>
            {
            }

            public class Library
            {
                private readonly Mock<string> _shelf = new();

                public Mock<string> Shelf => _shelf;
            }
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "Library.cs", referenceTestFrameworks: false);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    private static string Specification(string member) => $$"""
        public interface IShelf
        {
            int Count { get; }
        }

        public class StrictMock : Moq.Mock<IShelf>
        {
            public StrictMock() : base(Moq.MockBehavior.Strict)
            {
            }
        }

        public class BookSpecification
        {
            {{member}}
        }
        """;
}
