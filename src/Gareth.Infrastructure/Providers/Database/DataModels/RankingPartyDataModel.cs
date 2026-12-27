using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record RankingPartyDataModel
{
    [BsonElement("masterQuestEpisodeId")]
    public long MasterQuestEpisodeId { get; init; }

    [BsonElement("partyId")]
    public int PartyId { get; init; }

    [BsonElement("slots")]
    public List<PartySlotDataModel> Slots { get; init; } = [];

    [BsonElement("masterItemIds")]
    public List<long> MasterItemIds { get; init; } = [];

    [BsonElement("masterUserTitleId")]
    public long MasterUserTitleId { get; init; }

    [BsonElement("masterUserTitleIdForEfficacy")]
    public long MasterUserTitleIdForEfficacy { get; init; }

    [BsonElement("isSelected")]
    public bool IsSelected { get; init; }

    [BsonElement("score")]
    public long Score { get; init; }
}
