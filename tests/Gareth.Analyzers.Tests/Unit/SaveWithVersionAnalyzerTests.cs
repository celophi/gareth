using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers.Tests.Unit;

public sealed class SaveWithVersionAnalyzerTests
{
    private const string MongoAssemblyName = "MongoDB.Driver";

    private const string MongoSource = """
        using System;
        using System.Linq.Expressions;
        using System.Threading.Tasks;

        namespace MongoDB.Driver
        {
            public class BsonDocument
            {
            }

            public class UpdateDefinition<T>
            {
                public static implicit operator UpdateDefinition<T>(BsonDocument document) => new();

                public static implicit operator UpdateDefinition<T>(string json) => new();
            }

            public static class Builders<T>
            {
                public static UpdateDefinition<T> Set(string field, object value) => new();
            }

            public interface IMongoCollection<T>
            {
                Task BulkWriteAsync(T[] documents);

                Task UpdateManyAsync(Expression<Func<T, bool>> which, UpdateDefinition<T> change);

                Task InsertOneAsync(T document);
            }

            public static class IMongoCollectionExtensions
            {
                public static Task ReplaceOneAsync<T>(this IMongoCollection<T> collection, Expression<Func<T, bool>> which, T document) => Task.CompletedTask;

                public static Task FindOneAndReplaceAsync<T>(this IMongoCollection<T> collection, Expression<Func<T, bool>> which, T document) => Task.CompletedTask;

                public static Task UpdateOneAsync<T>(this IMongoCollection<T> collection, Expression<Func<T, bool>> which, UpdateDefinition<T> change) => Task.CompletedTask;
            }
        }
        """;

    private const string StoreSource = """
        using System;
        using System.Threading.Tasks;
        using MongoDB.Driver;

        public interface IVersionedDataModel
        {
            long Version { get; }
        }

        public sealed record RoomDataModel(string Id, long Version) : IVersionedDataModel;

        public sealed record NoticeDataModel(string Id, string Title);

        public enum DocumentSave
        {
            Saved,
            Conflict,
        }

        public interface IRoomRepository
        {
            Task<bool> TrySaveAsync(RoomDataModel room);

            Task<DocumentSave> SaveRoomAsync(RoomDataModel room);

            Task<bool> DeleteAsync(string id);
        }
        """;

    private const string Wipes = "'{0}' overwrites a whole document, even when someone saved it a moment ago. Save it through VersionedSaves, or update only the fields that change.";
    private const string Unraised = "'{0}' changes a 'RoomDataModel' without raising its version, so another request can undo it. Go through VersionedSaves.";
    private const string Raw = "This update is written by hand, so nothing shows whether it overwrites a whole document. Save it through VersionedSaves, or name the fields that change with Builders.";
    private const string Dropped = "Nobody looks at the answer of '{0}', so a save that lost to another one goes unnoticed. When it wasn't saved, load again and make the change again, as SaveTries does.";

    private readonly SaveWithVersionAnalyzer _analyzer = new();

    [Theory(DisplayName = "Save with version analyzer should report a provider that ")]
    [InlineData("replaces a document", "public Task RunAsync(NoticeDataModel notice) => notices.ReplaceOneAsync(stored => stored.Id == notice.Id, notice);", Wipes, "ReplaceOneAsync")]
    [InlineData("finds and replaces a document", "public Task RunAsync(NoticeDataModel notice) => notices.FindOneAndReplaceAsync(stored => stored.Id == notice.Id, notice);", Wipes, "FindOneAndReplaceAsync")]
    [InlineData("writes documents in bulk", "public Task RunAsync(NoticeDataModel notice) => notices.BulkWriteAsync([notice]);", Wipes, "BulkWriteAsync")]
    [InlineData("hands a bulk write on without calling it", "public Func<NoticeDataModel[], Task> Run() => notices.BulkWriteAsync;", Wipes, "BulkWriteAsync")]
    [InlineData("updates one versioned document", "public Task RunAsync() => rooms.UpdateOneAsync(stored => stored.Id == \"1\", Builders<RoomDataModel>.Set(\"status\", 3));", Unraised, "UpdateOneAsync")]
    [InlineData("updates many versioned documents", "public Task RunAsync() => rooms.UpdateManyAsync(stored => stored.Id == \"1\", Builders<RoomDataModel>.Set(\"status\", 3));", Unraised, "UpdateManyAsync")]
    [InlineData("updates versioned documents of any type", "public Task RunAsync<T>(IMongoCollection<T> any) where T : IVersionedDataModel => any.UpdateManyAsync(stored => true, Builders<T>.Set(\"status\", 3));", "'{0}' changes a 'T' without raising its version, so another request can undo it. Go through VersionedSaves.", "UpdateManyAsync")]
    [InlineData("updates with a document written by hand", "public Task RunAsync() => notices.UpdateOneAsync(stored => stored.Id == \"1\", new BsonDocument());", Raw, "")]
    [InlineData("updates with JSON written by hand", "public Task RunAsync() => notices.UpdateOneAsync(stored => stored.Id == \"1\", \"{}\");", Raw, "")]
    public async Task Test1(string _, string method, string message, string called)
    {
        Given("such a provider");
        var source = WithClass("NoticeProvider", method);

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect the write reported, with the way to do it");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture))
            .Should().Equal(message.Replace("{0}", called, StringComparison.Ordinal));
    }

    [Theory(DisplayName = "Save with version analyzer should report a service that ")]
    [InlineData("awaits a save and ignores the answer", "public async Task RunAsync(RoomDataModel room) { await repository.TrySaveAsync(room); }", "TrySaveAsync")]
    [InlineData("throws the answer away", "public async Task RunAsync(RoomDataModel room) { _ = await repository.TrySaveAsync(room); }", "TrySaveAsync")]
    [InlineData("starts a save and forgets it", "public void Run(RoomDataModel room) { repository.TrySaveAsync(room); }", "TrySaveAsync")]
    [InlineData("returns the save as a task without an answer", "public Task RunAsync(RoomDataModel room) => repository.TrySaveAsync(room);", "TrySaveAsync")]
    [InlineData("hides the answer in a lambda", "public Func<Task> Run(RoomDataModel room) => () => repository.TrySaveAsync(room);", "TrySaveAsync")]
    [InlineData("ignores whether a document was saved", "public async Task RunAsync(RoomDataModel room) { await repository.SaveRoomAsync(room); }", "SaveRoomAsync")]
    public async Task Test2(string _, string method, string called)
    {
        Given("such a service");
        var source = WithClass("RoomService", method);

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect the ignored answer reported");
        diagnostics.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture))
            .Should().Equal(Dropped.Replace("{0}", called, StringComparison.Ordinal));
    }

    [Theory(DisplayName = "Save with version analyzer should not report ")]
    [InlineData("VersionedSaves itself", "VersionedSaves", "public Task RunAsync() => rooms.UpdateOneAsync(stored => stored.Id == \"1\", new BsonDocument());")]
    [InlineData("an update of named fields", "NoticeProvider", "public Task RunAsync() => notices.UpdateOneAsync(stored => stored.Id == \"1\", Builders<NoticeDataModel>.Set(\"title\", \"New\"));")]
    [InlineData("a new document", "NoticeProvider", "public Task RunAsync(RoomDataModel room) => rooms.InsertOneAsync(room);")]
    [InlineData("a method of our own with the driver's name", "NoticeProvider", "public Task ReplaceOneAsync() => Task.CompletedTask; public Task RunAsync() => ReplaceOneAsync();")]
    [InlineData("a service that looks at the answer", "RoomService", "public async Task RunAsync(RoomDataModel room) { if (!await repository.TrySaveAsync(room)) { throw new InvalidOperationException(); } }")]
    [InlineData("a service that passes the answer on", "RoomService", "public Task<bool> RunAsync(RoomDataModel room) => repository.TrySaveAsync(room);")]
    [InlineData("a service that keeps the answer as an object", "RoomService", "public async Task<object> RunAsync(RoomDataModel room) => await repository.TrySaveAsync(room);")]
    [InlineData("a service that ignores whether a delete found anything", "RoomService", "public async Task RunAsync() { await repository.DeleteAsync(\"1\"); }")]
    public async Task Test3(string _, string className, string method)
    {
        Given("that class");
        var source = WithClass(className, method);

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Save with version analyzer should not report a test project")]
    public async Task Test4()
    {
        Given("a test that saves without looking at the answer");
        var source = WithClass("RoomTests", "public Task RunAsync(RoomDataModel room) => repository.TrySaveAsync(room);");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source, referenceTestFrameworks: true);

        Then("I expect nothing reported");
        diagnostics.Should().BeEmpty();
    }

    [Fact(DisplayName = "Save with version analyzer should report an error that can't be switched off, with a link to the rule")]
    public async Task Test5()
    {
        Given("a provider that replaces a document");
        var source = WithClass("NoticeProvider", "public Task RunAsync(NoticeDataModel notice) => notices.ReplaceOneAsync(stored => stored.Id == notice.Id, notice);");

        When("I analyze the file");
        var diagnostics = await AnalyzeAsync(source);

        Then("I expect an error for rule BSP0030, linked to its documentation and not configurable");
        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("BSP0030");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Descriptor.HelpLinkUri.Should().Be("https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#bsp0030");
        diagnostic.Descriptor.CustomTags.Should().Contain(WellKnownDiagnosticTags.NotConfigurable);
    }

    private Task<IReadOnlyList<Diagnostic>> AnalyzeAsync(string source, bool referenceTestFrameworks = false) =>
        AnalyzerRunner.GetDiagnosticsAsync(
            _analyzer, source, externalSource: MongoSource, externalAssemblyName: MongoAssemblyName, referenceTestFrameworks: referenceTestFrameworks);

    private static string WithClass(string name, string method) =>
        $$"""
        {{StoreSource}}

        public sealed class {{name}}(IMongoCollection<RoomDataModel> rooms, IMongoCollection<NoticeDataModel> notices, IRoomRepository repository)
        {
            public object[] Everything => [rooms, notices, repository];

            {{method}}
        }
        """;
}
