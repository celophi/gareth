using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record DataTransferDataModel : IVersionedDataModel
{
    [BsonId]
    public long Number { get; init; }

    [BsonElement("code")]
    public string Code { get; init; } = string.Empty;

    [BsonElement("issuedAt")]
    public long IssuedAt { get; init; }

    [BsonElement("passwordHash")]
    public string? PasswordHash { get; init; }

    [BsonElement("failedTries")]
    public int FailedTries { get; init; }

    [BsonElement("token")]
    public string? Token { get; init; }

    [BsonElement("transferUuid")]
    public string? TransferUuid { get; init; }

    [BsonElement("verifiedAt")]
    public long? VerifiedAt { get; init; }

    [BsonElement("version")]
    public long Version { get; init; }
}
