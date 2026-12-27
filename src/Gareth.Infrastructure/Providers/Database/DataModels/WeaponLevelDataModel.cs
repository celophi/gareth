using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record WeaponLevelDataModel
{
    [BsonElement("weaponType")]
    public int WeaponType { get; init; }

    [BsonElement("exp")]
    public int Exp { get; init; }

    [BsonElement("level")]
    public int Level { get; init; }
}
