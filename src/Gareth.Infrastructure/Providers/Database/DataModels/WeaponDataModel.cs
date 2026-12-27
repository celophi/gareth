using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record WeaponDataModel
{
    [BsonElement("masterWeaponId")]
    public long MasterWeaponId { get; init; }

    [BsonElement("registeredAt")]
    public long RegisteredAt { get; init; }
}
