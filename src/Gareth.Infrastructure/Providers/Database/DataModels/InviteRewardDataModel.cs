using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record InviteRewardDataModel
{
    [BsonElement("masterInviteConditionId")]
    public long MasterInviteConditionId { get; init; }

    [BsonElement("count")]
    public int Count { get; init; }
}
