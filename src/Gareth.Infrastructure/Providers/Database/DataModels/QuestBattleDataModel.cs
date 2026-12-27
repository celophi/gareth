using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record QuestBattleDataModel
{
    [BsonElement("masterQuestChapterId")]
    public long MasterQuestChapterId { get; init; }

    [BsonElement("enemies")]
    public List<QuestEnemyDropsDataModel> Enemies { get; init; } = [];

    [BsonElement("continueCount")]
    public int ContinueCount { get; init; }

    [BsonElement("partyId")]
    public int PartyId { get; init; }

    [BsonElement("boostItemIds")]
    public List<long> BoostItemIds { get; init; } = [];

    [BsonElement("roster")]
    public List<QuestEnemyDataModel> Roster { get; init; } = [];

    [BsonElement("helpers")]
    public List<QuestHelperDataModel> Helpers { get; init; } = [];

    [BsonElement("coopRoomId")]
    public string? CoopRoomId { get; init; }
}
