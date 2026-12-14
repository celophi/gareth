using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public class ProviderOnlyApiAnalyzerTests
{
    private const string Clock = "Take a TimeProvider, so tests can control the clock.";
    private const string Ids = "Take an IGuidProvider, so tests can control new ids.";
    private const string Draws = "Take an IRandomProvider, so tests can control draws and rolls.";
    private const string Files = "Take a provider that reaches the files, so tests can control what is on disk.";

    private readonly ProviderOnlyApiAnalyzer _analyzer = new();

    [Theory(DisplayName = "Provider-only API analyzer should report the use in production code when it is ")]
    [InlineData("DateTime.Now", "public object Use() => DateTime.Now;", "DateTime.Now", "DateTime.Now", Clock)]
    [InlineData("DateTime.UtcNow", "public object Use() => DateTime.UtcNow;", "DateTime.UtcNow", "DateTime.UtcNow", Clock)]
    [InlineData("DateTime.Today", "public object Use() => DateTime.Today;", "DateTime.Today", "DateTime.Today", Clock)]
    [InlineData("DateTimeOffset.Now", "public object Use() => DateTimeOffset.Now;", "DateTimeOffset.Now", "DateTimeOffset.Now", Clock)]
    [InlineData("DateTimeOffset.UtcNow", "public object Use() => DateTimeOffset.UtcNow;", "DateTimeOffset.UtcNow", "DateTimeOffset.UtcNow", Clock)]
    [InlineData("Guid.NewGuid", "public object Use() => Guid.NewGuid();", "Guid.NewGuid()", "Guid.NewGuid", Ids)]
    [InlineData("Guid.NewGuid as a method group", "public Func<Guid> Use() => Guid.NewGuid;", "Guid.NewGuid", "Guid.NewGuid", Ids)]
    [InlineData("Guid.CreateVersion7", "public object Use() => Guid.CreateVersion7();", "Guid.CreateVersion7()", "Guid.CreateVersion7", Ids)]
    [InlineData("Guid.CreateVersion7 with a time", "public object Use() => Guid.CreateVersion7(DateTimeOffset.MinValue);", "Guid.CreateVersion7(DateTimeOffset.MinValue)", "Guid.CreateVersion7", Ids)]
    [InlineData("a new Random", "public object Use() => new Random(7);", "new Random(7)", "new Random", Draws)]
    [InlineData("Random.Shared", "public object Use() => Random.Shared;", "Random.Shared", "Random.Shared", Draws)]
    [InlineData("a Random it was given", "public int Use(Random random) => random.Next(6);", "random.Next(6)", "Random.Next", Draws)]
    [InlineData("File", "public object Use() => System.IO.File.Exists(\"books.json\");", "System.IO.File.Exists(\"books.json\")", "File.Exists", Files)]
    [InlineData("Directory", "public object Use() => System.IO.Directory.GetFiles(\"books\");", "System.IO.Directory.GetFiles(\"books\")", "Directory.GetFiles", Files)]
    [InlineData("File through a using static", "public object Use() => Exists(\"books.json\");", "Exists(\"books.json\")", "File.Exists", Files)]
    public async Task Test1(string _, string member, string expectedUse, string expectedName, string expectedAdvice)
    {
        Given("a class in production code with the use");
        var source = $$"""
            using System;
            using static System.IO.File;

            namespace Library;

            public class Shelf
            {
                {{member}}
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect a single error for rule BSP0006 that names the member and the provider to take");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0006");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"Don't use {expectedName} outside a provider. {expectedAdvice}");

        Then("I expect it to be at the use");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be(expectedUse);
    }

    [Fact(DisplayName = "Provider-only API analyzer should report a chain of Random calls once, where the Random comes from")]
    public async Task Test2()
    {
        Given("a method that rolls with the shared Random");
        var source = """
            using System;

            namespace Library;

            public class Dice
            {
                public int Roll() => Random.Shared.Next(1, 7);
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect one error, at Random.Shared");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().StartWith("Don't use Random.Shared outside a provider.");
    }

    [Theory(DisplayName = "Provider-only API analyzer should not report a use of ")]
    [InlineData("a TimeProvider", "public object Use(TimeProvider time) => time.GetUtcNow();")]
    [InlineData("a fixed time", "public object Use() => DateTime.MinValue.AddDays(1);")]
    [InlineData("a known GUID", "public object Use() => Guid.Empty;")]
    [InlineData("a parsed GUID", "public object Use() => Guid.Parse(\"0190f5a0-0000-7000-8000-000000000000\");")]
    [InlineData("a path", "public object Use() => System.IO.Path.Combine(\"books\", \"shelf.json\");")]
    [InlineData("a member's name", "public object Use() => nameof(System.IO.File.Exists);")]
    public async Task Test3(string _, string member)
    {
        Given("a class in production code with the use");
        var source = $$"""
            using System;

            namespace Library;

            public class Shelf
            {
                {{member}}
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "Provider-only API analyzer should not report a use in a provider when its namespace is ")]
    [InlineData("Library.Providers")]
    [InlineData("Library.Providers.Clock")]
    [InlineData("Providers")]
    public async Task Test4(string providerNamespace)
    {
        Given("a provider that reads the clock, makes ids, rolls dice and reads files");
        var source = $$"""
            using System;

            namespace {{providerNamespace}};

            public class SystemProvider
            {
                public object Now() => DateTimeOffset.UtcNow;
                public object NewId() => Guid.CreateVersion7();
                public int Roll() => Random.Shared.Next(1, 7);
                public object Read() => System.IO.File.ReadAllText("books.json");
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "Provider-only API analyzer should report a use outside a Providers namespace when ")]
    [InlineData("the namespace only starts with Providers", "Library.ProvidersAndMore", "Clock")]
    [InlineData("only the class is named like a provider", "Library.Time", "ClockProvider")]
    public async Task Test5(string _, string sourceNamespace, string className)
    {
        Given("a class that reads the clock");
        var source = $$"""
            using System;

            namespace {{sourceNamespace}};

            public class {{className}}
            {
                public object Now() => DateTimeOffset.UtcNow;
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect the use to be reported");
        diagnostics.Should().ContainSingle().Which.Id.Should().Be("BSP0006");
    }

    [Fact(DisplayName = "Provider-only API analyzer should not report a use in a project that references a test framework")]
    public async Task Test6()
    {
        Given("a test that makes a temporary directory");
        var source = """
            using System;
            using Xunit;

            namespace Library.Tests;

            public class ShelfTests
            {
                [Fact]
                public void Test1() => System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString()));
            }
            """;

        When("I analyze the source with the test framework referenced");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "Provider-only API analyzer should not report a use in generated code when it is ")]
    [InlineData("a file whose name ends in .g.cs", "Shelf.g.cs", "")]
    [InlineData("a file that starts with an auto-generated comment", "Shelf.cs", "// <auto-generated/>\n")]
    public async Task Test7(string _, string filePath, string header)
    {
        Given("generated code that reads the clock");
        var source = header + """
            using System;

            namespace Library;

            public class Shelf
            {
                public object Now() => DateTime.UtcNow;
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, filePath, referenceTestFrameworks: false);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Provider-only API analyzer should not report a use with a SuppressMessage attribute that gives a reason")]
    public async Task Test8()
    {
        Given("a method that reads files from disk, with the rule suppressed");
        var source = """
            using System.Diagnostics.CodeAnalysis;

            namespace Library;

            public class AssetServer
            {
                [SuppressMessage("Testability", "BSP0006", Justification = "It serves files straight from disk.")]
                public bool Has(string path) => System.IO.File.Exists(path);
            }
            """;

        When("I analyze the source");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, referenceTestFrameworks: false);

        Then("I expect nothing to be reported");
        diagnostics.Should().BeEmpty();
    }
}
