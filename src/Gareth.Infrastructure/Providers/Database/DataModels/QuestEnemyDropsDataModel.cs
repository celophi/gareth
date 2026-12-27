using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record QuestEnemyDropsDataModel
{
    [BsonElement("enemyId")]
    public long EnemyId { get; init; }

    [BsonElement("masterQuestDropIds")]
    public List<long> MasterQuestDropIds { get; init; } = [];
}
