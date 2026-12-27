using System.Linq.Expressions;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Gareth.Infrastructure.Providers.Database;

internal static class VersionedSaves
{
    public const string VersionElement = "version";

    private const string IdElement = "_id";

    public static Task<DocumentSave> SaveAsync<T>(this IMongoCollection<T> collection, T document)
        where T : IVersionedDataModel => WriteAsync(collection, document, isAdded: false);

    public static Task<DocumentSave> AddOrSaveAsync<T>(this IMongoCollection<T> collection, T document)
        where T : IVersionedDataModel => WriteAsync(collection, document, isAdded: document.Version == 0);

    public static Task ChangeManyAsync<T>(this IMongoCollection<T> collection, Expression<Func<T, bool>> which, UpdateDefinition<T> change)
        where T : IVersionedDataModel =>
        collection.UpdateManyAsync(which, Builders<T>.Update.Combine(change, Builders<T>.Update.Inc(VersionElement, 1L)));

    private static async Task<DocumentSave> WriteAsync<T>(IMongoCollection<T> collection, T document, bool isAdded)
        where T : IVersionedDataModel
    {
        var filter = Builders<T>.Filter;
        var sameVersion = document.Version == 0
            ? filter.Or(filter.Eq(VersionElement, 0L), filter.Exists(VersionElement, false))
            : filter.Eq(VersionElement, document.Version);
        var fields = document.ToBsonDocument();
        var id = fields[IdElement];
        fields.Remove(IdElement);
        fields[VersionElement] = document.Version + 1;

        try
        {
            var result = await collection.UpdateOneAsync(
                filter.And(filter.Eq(IdElement, id), sameVersion),
                new BsonDocument("$set", fields),
                new UpdateOptions { IsUpsert = isAdded });

            return result.MatchedCount == 1 || result.UpsertedId is not null ? DocumentSave.Saved : DocumentSave.Conflict;
        }
        catch (MongoWriteException exception) when (exception.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return DocumentSave.Conflict;
        }
    }
}
