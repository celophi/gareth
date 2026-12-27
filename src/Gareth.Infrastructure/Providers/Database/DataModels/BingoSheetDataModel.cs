using MongoDB.Bson.Serialization.Attributes;

namespace Gareth.Infrastructure.Providers.Database.DataModels;

[BsonIgnoreExtraElements]
internal sealed record BingoSheetDataModel
{
    [BsonElement("masterBingoMissionSheetId")]
    public long MasterBingoMissionSheetId { get; init; }

    [BsonElement("lineCount")]
    public int LineCount { get; init; }
}
