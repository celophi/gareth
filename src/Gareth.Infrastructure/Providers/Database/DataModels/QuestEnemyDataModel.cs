using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record QuestEnemyDataModel
{
    [BsonElement("enemyId")]
    public long EnemyId { get; init; }

    [BsonElement("masterEnemyId")]
    public long MasterEnemyId { get; init; }

    [BsonElement("masterQuestDropGroupId")]
    public long MasterQuestDropGroupId { get; init; }

    [BsonElement("isRandom")]
    public bool IsRandom { get; init; }

    [BsonElement("appearCount")]
    public int AppearCount { get; init; }
}
