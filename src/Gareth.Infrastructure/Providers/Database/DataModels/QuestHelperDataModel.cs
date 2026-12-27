using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record QuestHelperDataModel
{
    [BsonElement("friend")]
    public long Friend { get; init; }

    [BsonElement("attribute")]
    public int Attribute { get; init; }
}
