using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record CoopRoomGuestDataModel
{
    [BsonElement("number")]
    public long Number { get; init; }

    [BsonElement("seat")]
    public int Seat { get; init; }
}
