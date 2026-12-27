using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class MongoInProvidersAnalyzerTests
{
    private const string MongoSource = """
        namespace MongoDB.Bson
        {
            public class BsonDocument
            {
                public int ElementCount => 0;

                public void Remove(string name)
                {
                }
            }

            public static class BsonExtensionMethods
            {
                public static BsonDocument ToBsonDocument(this object value) => new();
            }

            public sealed class BsonIdAttribute : System.Attribute
            {
            }
        }
        """;

    private const string MongoAssemblyName = "MongoDB.Bson";

    private readonly MongoInProvidersAnalyzer _analyzer = new();

    [Theory(DisplayName = "Mongo in providers analyzer should report code outside a Providers namespace with ")]
    [InlineData("a method that reads a BSON document", "public void Test1() { var document = Book.ToBsonDocument(); document.Remove(\"_id\"); }", "Test1", "ToBsonDocument")]
    [InlineData("a field of a MongoDB type", "private readonly BsonDocument _document = new();", "_document", "BsonDocument")]
    [InlineData("a constructor that makes a BSON document", "public RepositoryTests() { _ = Book.ToBsonDocument(); }", "RepositoryTests", "ToBsonDocument")]
    [InlineData("a lambda that reads a BSON document", "public void Test1() { System.Func<int> count = () => Book.ToBsonDocument().ElementCount; _ = count(); }", "Test1", "ToBsonDocument")]
    [InlineData("a property with a mapping attribute", "[BsonId] public string Id { get; set; } = string.Empty;", "Id", "BsonId")]
    [InlineData("a nested class with a mapping attribute", "private sealed class Data { [BsonId] public string Id { get; set; } = string.Empty; }", "Id", "BsonId")]
    [InlineData("an array of BSON documents", "public void Test1() { var documents = new BsonDocument[1]; _ = documents.Length; }", "Test1", "BsonDocument")]
    public async Task Test1(string _, string member, string memberName, string reported)
    {
        Given("a test class in a repositories namespace with that member");
        var source = TestClass("Library.Tests.Unit.Repositories", member);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "RepositoryTests.cs", externalSource: MongoSource, externalAssemblyName: MongoAssemblyName);

        Then("I expect the member reported once, at its first use of MongoDB");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"'{memberName}' uses MongoDB directly. Only a provider and its tests, in a Providers namespace, may: go through the provider instead.");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be(reported);
    }

    [Theory(DisplayName = "Mongo in providers analyzer should not report ")]
    [InlineData("a provider test that reads a BSON document", "Library.Tests.Unit.Providers", "public void Test1() { _ = Book.ToBsonDocument(); }", true, true)]
    [InlineData("a test that doesn't use MongoDB", "Library.Tests.Unit.Repositories", "public void Test1() { _ = Book.Length; }", true, true)]
    [InlineData("a provider that saves a BSON document", "Library.Infrastructure.Providers.Database", "public void Save() { _ = Book.ToBsonDocument(); }", false, true)]
    [InlineData("a test in a project without MongoDB", "Library.Tests.Unit.Repositories", "public void Test1() { _ = Book.Length; }", true, false)]
    public async Task Test2(string _, string ns, string member, bool referenceTestFrameworks, bool referenceMongo)
    {
        Given("such a class");
        var source = referenceMongo ? TestClass(ns, member) : TestClass(ns, member).Replace("using MongoDB.Bson;", string.Empty, StringComparison.Ordinal);

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer,
            source,
            "RepositoryTests.cs",
            externalSource: referenceMongo ? MongoSource : "namespace Shelves { public class Shelf { } }",
            referenceTestFrameworks: referenceTestFrameworks,
            externalAssemblyName: referenceMongo ? MongoAssemblyName : "Shelves");

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Mongo in providers analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test3()
    {
        Given("a repository test that reads a BSON document");
        var source = TestClass("Library.Tests.Unit.Repositories", "public void Test1() { _ = Book.ToBsonDocument(); }");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "RepositoryTests.cs", externalSource: MongoSource, externalAssemblyName: MongoAssemblyName);

        Then("I expect a single error for rule BSP0017, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0017");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0017");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    [Theory(DisplayName = "Mongo in providers analyzer should report production code that uses MongoDB from ")]
    [InlineData("a repository", "Library.Infrastructure.Repositories")]
    [InlineData("a feature's own namespace", "Library.Infrastructure.Notices")]
    [InlineData("a namespace that only starts with Providers", "Library.ProvidersOfBooks")]
    public async Task Test4(string _, string ns)
    {
        Given("a class in that namespace, in a project without a test framework");
        var source = TestClass(ns, "public void Save() { _ = Book.ToBsonDocument(); }");

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, "RepositoryTests.cs", externalSource: MongoSource, referenceTestFrameworks: false, externalAssemblyName: MongoAssemblyName);

        Then("I expect the method reported");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture).Should().StartWith("'Save' uses MongoDB directly.");
    }

    [Fact(DisplayName = "Mongo in providers analyzer should report top-level statements that use MongoDB, by the name Program")]
    public async Task Test5()
    {
        Given("a program that makes a BSON document in its top-level statements");
        const string source = """
            using MongoDB.Bson;

            _ = "Dune".ToBsonDocument();
            """;

        When("I analyze the file");
        var diagnostics = await AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, "Program.cs", externalSource: MongoSource, outputKind: OutputKind.ConsoleApplication, externalAssemblyName: MongoAssemblyName);

        Then("I expect the program reported");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture).Should().StartWith("'Program' uses MongoDB directly.");
    }

    private static string TestClass(string ns, string member) => $$"""
        using MongoDB.Bson;

        namespace {{ns}};

        public class RepositoryTests
        {
            private const string Book = "Dune";

            {{member}}
        }
        """;
}
