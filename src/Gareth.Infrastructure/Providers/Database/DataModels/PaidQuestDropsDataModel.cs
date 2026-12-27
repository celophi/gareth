using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record PaidQuestDropsDataModel
{
    [BsonElement("masterQuestChapterId")]
    public long MasterQuestChapterId { get; init; }

    [BsonElement("masterQuestDropIds")]
    public List<long> MasterQuestDropIds { get; init; } = [];
}
