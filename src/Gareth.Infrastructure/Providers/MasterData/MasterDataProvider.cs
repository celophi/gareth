using System.Globalization;
using System.Text.Json;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Shared.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider(MasterDataOptions options, GameCalendar calendar) : IMasterDataProvider
{
    private static readonly JsonSerializerOptions SerializationOptions = new() { PropertyNameCaseInsensitive = true };

    private static readonly HashSet<string> BuiltTables = [.. Tables.Select(table => $"{table.Name}.json")];

    public static IReadOnlyList<MasterTableLayout> Tables => MasterTableLayouts.Version1131;

    private readonly Dictionary<string, long> defineValues = Load("MasterDefineValue.json", ReadDefineValues, options.Directory);
    private readonly Dictionary<string, ReleaseWindow> releases = Load("MasterRelease.json", stream => ReadReleases(stream, calendar), options.Directory);

    public long DefineValueOf(string defineName) => defineValues.GetValueOrDefault(defineName);

    private static Dictionary<TKey, TValue> Load<TKey, TValue>(
        string fileName,
        Func<Stream, Dictionary<TKey, TValue>> read,
        string directory)
        where TKey : notnull
    {
        if (!BuiltTables.Contains(fileName))
        {
            throw new InvalidOperationException($"{fileName} is not a table the tools build. Add it to MasterTableLayouts.");
        }

        var path = Path.Combine(directory, fileName);
        if (!File.Exists(path))
        {
            return [];
        }

        using var stream = File.OpenRead(path);

        return read(stream);
    }

    private static Dictionary<string, ReleaseWindow> ReadReleases(Stream stream, GameCalendar calendar) =>
        JsonSerializer.Deserialize<List<ReleaseRow>>(stream, SerializationOptions)!
            .ToDictionary(
                row => row.ReleaseLabel,
                row => new ReleaseWindow(TimeOf(row.OpenAt, calendar), TimeOf(row.CloseAt, calendar), row.IsLocal));

    private static DateTime? TimeOf(string? text, GameCalendar calendar) =>
        DateTime.TryParseExact(text, "yyyy/M/d H:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? calendar.ActualAt(time)
            : null;

    private static Dictionary<int, int> ReadItemColumnByInt(Stream stream, string idColumn, string column) =>
        JsonSerializer.Deserialize<List<JsonElement>>(stream, SerializationOptions)!
            .ToDictionary(row => row.GetProperty(idColumn).GetInt32(), row => row.GetProperty(column).GetInt32());

    private ReleaseWindow ReleaseOf(string? releaseLabel) =>
        releaseLabel is not null && releases.TryGetValue(releaseLabel, out var release) ? release : ReleaseWindow.Never;

    private static int WholeNumberOf(string? text) => int.TryParse(text, CultureInfo.InvariantCulture, out var value) ? value : 0;

    private static long LongNumberOf(string? text) => long.TryParse(text, CultureInfo.InvariantCulture, out var value) ? value : 0;

    private static Dictionary<long, int> ReadItemColumn(Stream stream, string idColumn, string column) =>
        JsonSerializer.Deserialize<List<JsonElement>>(stream, SerializationOptions)!
            .ToDictionary(row => row.GetProperty(idColumn).GetInt64(), row => row.GetProperty(column).GetInt32());

    private static Dictionary<long, string?> ReadReleaseLabels(Stream stream, string idColumn) =>
        JsonSerializer.Deserialize<List<JsonElement>>(stream, SerializationOptions)!
            .ToDictionary(
                row => row.GetProperty(idColumn).GetInt64(),
                row => row.TryGetProperty("ReleaseLabel", out var release) ? release.GetString() : null);

    private static Dictionary<string, long> ReadDefineValues(Stream stream) =>
        JsonSerializer.Deserialize<List<DefineValueRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.DefineName, row => row.Value);

    private sealed record ReleaseRow
    {
        public string ReleaseLabel { get; init; } = string.Empty;

        public string? OpenAt { get; init; }

        public string? CloseAt { get; init; }

        public bool IsLocal { get; init; }
    }

    private sealed record DefineValueRow
    {
        public string DefineName { get; init; } = string.Empty;

        public long Value { get; init; }
    }
}
