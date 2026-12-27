using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class StoredTypeAttributesAnalyzerTests
{
    private const string MongoSource = """
        namespace MongoDB.Driver
        {
            public interface IMongoCollection<T>
            {
            }

            public interface IMongoDatabase
            {
                IMongoCollection<T> GetCollection<T>(string name);
            }
        }

        namespace MongoDB.Bson.Serialization
        {
            public class BsonClassMap
            {
                public static BsonClassMap LookupClassMap(System.Type type) => new();

                public static bool TryRegisterClassMap<T>(System.Action<BsonClassMap<T>> map) => true;

                public static BsonClassMap<T> RegisterClassMap<T>() => new();
            }

            public class BsonClassMap<T> : BsonClassMap
            {
            }
        }

        namespace MongoDB.Bson.Serialization.Conventions
        {
            public static class ConventionRegistry
            {
                public static void Register(string name)
                {
                }
            }
        }

        namespace MongoDB.Bson.Serialization.Attributes
        {
            public sealed class BsonElementAttribute : System.Attribute
            {
                public BsonElementAttribute()
                {
                }

                public BsonElementAttribute(string elementName)
                {
                }
            }

            public sealed class BsonIdAttribute : System.Attribute
            {
            }

            public sealed class BsonIgnoreAttribute : System.Attribute
            {
            }

            public sealed class BsonIgnoreExtraElementsAttribute : System.Attribute
            {
                public BsonIgnoreExtraElementsAttribute()
                {
                }

                public BsonIgnoreExtraElementsAttribute(bool ignoreExtraElements)
                {
                }
            }
        }
        """;

    private readonly StoredTypeAttributesAnalyzer _analyzer = new();

    [Theory(DisplayName = "Stored type attributes analyzer should report a stored type with ")]
    [InlineData("a property without an attribute", "public string Title { get; init; } = string.Empty;", "Title", "title")]
    [InlineData("a property whose BsonElement gives no name", "[BsonElement] public string Title { get; init; } = string.Empty;", "Title", "title")]
    [InlineData("a property that only its constructor sets", "public int PageCount { get; }", "PageCount", "pageCount")]
    [InlineData("a public field", "public int PageCount;", "PageCount", "pageCount")]
    public async Task Test1(string _, string member, string memberName, string savedName)
    {
        Given("a type stored in a collection, with that member");
        var source = Provider($$"""[BsonIgnoreExtraElements] public sealed class Book { {{member}} }""");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect the member reported at its name, with the attribute to add");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"'Book.{memberName}' doesn't say which name it's saved under. A type stored in MongoDB says how it's saved with attributes: " +
            $"add [BsonElement(\"{savedName}\")], or [BsonId] if it's the document's id.");
        ReportedText(diagnostic).Should().Be(memberName);
    }

    [Theory(DisplayName = "Stored type attributes analyzer should report a stored type that ")]
    [InlineData("doesn't ignore unknown fields", "public sealed class Book { }")]
    [InlineData("refuses unknown fields", "[BsonIgnoreExtraElements(false)] public sealed class Book { }")]
    public async Task Test2(string _, string type)
    {
        Given("such a type, stored in a collection");
        var source = Provider(type);

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect the type reported at its name, with the attribute to add");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            "'Book' doesn't say what happens to saved fields it doesn't know. A type stored in MongoDB says how it's saved with attributes: add [BsonIgnoreExtraElements].");
        ReportedText(diagnostic).Should().Be("Book");
    }

    [Theory(DisplayName = "Stored type attributes analyzer should report a type stored inside another, as ")]
    [InlineData("a property", "Page")]
    [InlineData("a property that may be null", "Page?")]
    [InlineData("a list", "System.Collections.Generic.List<Page>?")]
    [InlineData("an array", "Page[]?")]
    [InlineData("a dictionary's values", "System.Collections.Generic.Dictionary<string, Page>?")]
    public async Task Test3(string _, string propertyType)
    {
        Given("a stored type with attributes, holding a type without them");
        var source = Provider($$"""
            [BsonIgnoreExtraElements] public sealed class Book { [BsonElement("pages")] public {{propertyType}} Pages { get; init; } }
            [BsonIgnoreExtraElements] public struct Page { public int Number { get; init; } }
            """);

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect the inner type's property reported");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture).Should().StartWith("'Page.Number' doesn't say");
    }

    [Theory(DisplayName = "Stored type attributes analyzer should not report ")]
    [InlineData("a stored type with every attribute", """[BsonIgnoreExtraElements] public sealed record Book { [BsonId] public long Number { get; init; } [BsonElement("title")] public string Title { get; init; } = string.Empty; }""")]
    [InlineData("a property that isn't saved", "[BsonIgnoreExtraElements] public sealed class Book { [BsonIgnore] public Shelf? Shelf { get; init; } }")]
    [InlineData("a property worked out from others", "[BsonIgnoreExtraElements] public sealed class Book { public int Count => 1; }")]
    [InlineData("constants and private members", "[BsonIgnoreExtraElements] public sealed class Book { public const int Most = 5; private int _count = 1; public int Next() => _count++; }")]
    [InlineData("a type that holds itself", """[BsonIgnoreExtraElements] public sealed class Book { [BsonElement("sequel")] public Book? Sequel { get; init; } }""")]
    [InlineData("a type that isn't stored", "[BsonIgnoreExtraElements] public sealed class Book { } public sealed class Reader { public string Name { get; init; } = string.Empty; }")]
    public async Task Test4(string _, string types)
    {
        Given("a provider that stores a type");
        var source = Provider(types);

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "Stored type attributes analyzer should report ")]
    [InlineData("a class map", "BsonClassMap.TryRegisterClassMap<Book>(map => { });", "BsonClassMap.TryRegisterClassMap")]
    [InlineData("a class map without settings", "BsonClassMap.RegisterClassMap<Book>();", "BsonClassMap.RegisterClassMap")]
    [InlineData("a class map made by hand", "_ = new BsonClassMap<Book>();", "BsonClassMap")]
    [InlineData("a convention", "ConventionRegistry.Register(\"camelCase\");", "ConventionRegistry.Register")]
    public async Task Test5(string _, string statement, string name)
    {
        Given("a provider that maps a type that way");
        var source = Provider("[BsonIgnoreExtraElements] public sealed class Book { }", statement);

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect the mapping reported");
        diagnostics.Should().ContainSingle().Which.GetMessage(CultureInfo.InvariantCulture).Should().Be(
            $"'{name}' maps stored types away from the types themselves. A type stored in MongoDB says how it's saved with attributes: move the mapping onto the type.");
    }

    [Fact(DisplayName = "Stored type attributes analyzer should not report code that only reads a class map")]
    public async Task Test6()
    {
        Given("a provider that looks up how a type is saved");
        var source = Provider("[BsonIgnoreExtraElements] public sealed class Book { }", "_ = BsonClassMap.LookupClassMap(typeof(Book));");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Stored type attributes analyzer should report a type stored in two collections once")]
    public async Task Test7()
    {
        Given("a type without attributes, stored in two collections");
        var source = Provider("public sealed class Book { }", "database.GetCollection<Book>(\"oldBooks\");");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect the type reported once");
        diagnostics.Should().ContainSingle();
    }

    [Fact(DisplayName = "Stored type attributes analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test8()
    {
        Given("a stored type without attributes");
        var source = Provider("public sealed class Book { }");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect a single error for rule BSP0022, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0022");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0022");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    private Task<IReadOnlyList<Diagnostic>> AnalyzeAsync(string source) =>
        AnalyzerRunner.GetDiagnosticsAsync(_analyzer, source, "BookProvider.cs", externalSource: MongoSource, externalAssemblyName: "MongoDB.Driver");

    private static string ReportedText(Diagnostic diagnostic) =>
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken).ToString(diagnostic.Location.SourceSpan);

    private static string Provider(string types, string statement = "") => $$"""
        using MongoDB.Bson.Serialization;
        using MongoDB.Bson.Serialization.Attributes;
        using MongoDB.Bson.Serialization.Conventions;
        using MongoDB.Driver;

        namespace Library.Providers;

        public sealed class BookProvider
        {
            public void Open(IMongoDatabase database)
            {
                database.GetCollection<Book>("books");
                {{statement}}
            }
        }

        public sealed class Shelf
        {
            public int Count { get; init; }
        }

        {{types}}
        """;
}
