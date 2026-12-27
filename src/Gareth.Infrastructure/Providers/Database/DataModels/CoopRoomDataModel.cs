using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record CoopRoomDataModel : IVersionedDataModel
{
    [BsonId]
    public string Id { get; init; } = string.Empty;

    [BsonElement("number")]
    public int Number { get; init; }

    [BsonElement("masterQuestChapterId")]
    public long MasterQuestChapterId { get; init; }

    [BsonElement("status")]
    public int Status { get; init; }

    [BsonElement("needsNumber")]
    public bool NeedsNumber { get; init; }

    [BsonElement("minCharacterLevel")]
    public int MinCharacterLevel { get; init; }

    [BsonElement("isCleared")]
    public bool IsCleared { get; init; }

    [BsonElement("canAutoPlay")]
    public bool CanAutoPlay { get; init; }

    [BsonElement("message")]
    public string Message { get; init; } = string.Empty;

    [BsonElement("host")]
    public CoopRoomHostDataModel Host { get; init; } = new();

    [BsonElement("guests")]
    public List<CoopRoomGuestDataModel> Guests { get; init; } = [];

    [BsonElement("kicked")]
    public List<long> Kicked { get; init; } = [];

    [BsonElement("maxUserCount")]
    public int MaxUserCount { get; init; }

    [BsonElement("photonRoomName")]
    public string PhotonRoomName { get; init; } = string.Empty;

    [BsonElement("startHostUser")]
    public string StartHostUser { get; init; } = string.Empty;

    [BsonElement("applicationVersion")]
    public string ApplicationVersion { get; init; } = string.Empty;

    [BsonElement("assetHash")]
    public string AssetHash { get; init; } = string.Empty;

    [BsonElement("openedAt")]
    public long OpenedAt { get; init; }

    [BsonElement("playedAt")]
    public long? PlayedAt { get; init; }

    [BsonElement("checkedInAt")]
    public long CheckedInAt { get; init; }

    [BsonElement("version")]
    public long Version { get; init; }
}
