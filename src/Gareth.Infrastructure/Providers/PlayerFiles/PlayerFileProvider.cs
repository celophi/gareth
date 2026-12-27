using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Repositories.PlayerMapping;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;

namespace Gareth.Infrastructure.Providers.PlayerFiles;

internal sealed class PlayerFileProvider : IPlayerFileProvider
{
    private const string NumberField = "_id";

    private static readonly string[] FieldsOfItsServer = ["number", "version"];

    private static readonly JsonWriterSettings PlainJson = new() { OutputMode = JsonOutputMode.RelaxedExtendedJson };

    public string Write(Player player) => FieldsOf(PlayerDataMapping.DataOf(player)).ToJson(PlainJson);

    public Player Read(AccountNumber number, string json)
    {
        try
        {
            var file = BsonDocument.Parse(json);
            RemoveFieldsOfItsServer(file);
            var data = BsonSerializer.Deserialize<PlayerDataModel>(WithoutNulls(file));
            if (LostFieldOf(file, FieldsOf(data), string.Empty) is { } field)
            {
                throw Invalid($"This version of Gareth can't read the player save's field {field}.");
            }

            return PlayerDataMapping.PlayerOf(data with { Number = number.Value });
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or InvalidOperationException)
        {
            throw Invalid("The player save is damaged and can't be read.");
        }
    }

    private static BsonDocument FieldsOf(PlayerDataModel data)
    {
        var fields = data.ToBsonDocument();
        fields.Remove(NumberField);
        RemoveFieldsOfItsServer(fields);

        return fields;
    }

    private static void RemoveFieldsOfItsServer(BsonDocument fields)
    {
        foreach (var field in FieldsOfItsServer)
        {
            fields.Remove(field);
        }
    }

    private static BsonDocument WithoutNulls(BsonDocument fields) =>
        new(fields.Where(field => !field.Value.IsBsonNull).Select(field => new BsonElement(field.Name, WithoutNulls(field.Value))));

    private static BsonValue WithoutNulls(BsonValue value) => value switch
    {
        BsonDocument fields => WithoutNulls(fields),
        BsonArray entries => new BsonArray(entries.Where(entry => !entry.IsBsonNull).Select(WithoutNulls)),
        _ => value,
    };

    private static string? LostFieldOf(BsonValue file, BsonValue read, string path) => (file, read) switch
    {
        (BsonDocument fileFields, BsonDocument readFields) => fileFields
            .Select(field => LostFieldOf(field.Value, readFields.GetValue(field.Name, BsonNull.Value), $"{path}.{field.Name}".TrimStart('.')))
            .FirstOrDefault(lost => lost is not null),
        (BsonArray fileEntries, BsonArray readEntries) when fileEntries.Count == readEntries.Count => fileEntries
            .Select((entry, index) => LostFieldOf(entry, readEntries[index], $"{path}[{index}]"))
            .FirstOrDefault(lost => lost is not null),
        _ => file.CompareTo(read) == 0 ? null : path,
    };

    private static GameException Invalid(string details) => new(GameErrorType.AccountTransferInvalid, details);
}
