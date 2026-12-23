using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class MongoInProviderTestsAnalyzerTests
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
        }
        """;

    private const string MongoAssemblyName = "MongoDB.Bson";

    private readonly MongoInProviderTestsAnalyzer _analyzer = new();

    [Theory(DisplayName = "Mongo in provider tests analyzer should report a test outside a Providers namespace with ")]
    [InlineData("a method that reads a BSON document", "public void Test1() { var document = Book.ToBsonDocument(); document.Remove(\"_id\"); }", "Test1", "ToBsonDocument")]
    [InlineData("a field of a MongoDB type", "private readonly BsonDocument _document = new();", "_document", "BsonDocument")]
    [InlineData("a constructor that makes a BSON document", "public RepositoryTests() { _ = Book.ToBsonDocument(); }", "RepositoryTests", "ToBsonDocument")]
    [InlineData("a lambda that reads a BSON document", "public void Test1() { System.Func<int> count = () => Book.ToBsonDocument().ElementCount; _ = count(); }", "Test1", "ToBsonDocument")]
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
            $"'{memberName}' uses MongoDB directly. Only provider tests, in a Providers namespace, may: test through the provider or the repository instead.");
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan).Should().Be(reported);
    }

    [Theory(DisplayName = "Mongo in provider tests analyzer should not report ")]
    [InlineData("a provider test that reads a BSON document", "Library.Tests.Unit.Providers", "public void Test1() { _ = Book.ToBsonDocument(); }", true, true)]
    [InlineData("a test that doesn't use MongoDB", "Library.Tests.Unit.Repositories", "public void Test1() { _ = Book.Length; }", true, true)]
    [InlineData("code that uses MongoDB in a project without a test framework", "Library.Repositories", "public void Save() { _ = Book.ToBsonDocument(); }", false, true)]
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

    [Fact(DisplayName = "Mongo in provider tests analyzer should report an error that can't be switched off, with a link to the rule")]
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
