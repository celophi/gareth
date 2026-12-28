using System.Text.Json;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<int, int> userLevels = Load("MasterUserLevel.json", ReadUserLevels, options.Directory);
    private readonly Dictionary<long, int> episodeStaminaTypes = Load("MasterQuestEpisode.json", ReadEpisodeStaminaTypes, options.Directory);
    private readonly Dictionary<int, UserLevelRow> userLevelRows = Load("MasterUserLevel.json", ReadUserLevelRows, options.Directory);
    private readonly Dictionary<long, StaminaItemMasterInfo> staminaItems = Load("MasterStaminaItem.json", ReadStaminaItems, options.Directory);
    private readonly Dictionary<(int StaminaType, int SortOrder), int> staminaGemPrices = Load("MasterStaminaProduct.json", ReadStaminaGemPrices, options.Directory);

    public int MaxStaminaOf(int rankLevel, bool isEvent) =>
        userLevelRows.TryGetValue(rankLevel, out var row) ? isEvent ? row.MaxStaminaEvent : row.MaxStamina : 0;

    public int MaxFriendCountOf(int rankLevel) => userLevelRows.TryGetValue(rankLevel, out var row) ? row.MaxFriendCount : 0;

    public StaminaItemMasterInfo? FindStaminaItem(long masterItemId) => staminaItems.GetValueOrDefault(masterItemId);

    public int StaminaGemPriceOf(int staminaType, int sortOrder) => staminaGemPrices.GetValueOrDefault((staminaType, sortOrder));

    public IReadOnlyList<int> UserLevelExp => [.. userLevels.OrderBy(level => level.Key).Select(level => level.Value)];

    private static Dictionary<long, int> ReadEpisodeStaminaTypes(Stream stream) =>
        JsonSerializer.Deserialize<List<QuestEpisodeRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterQuestEpisodeId, row => row.StaminaType);

    private static Dictionary<int, UserLevelRow> ReadUserLevelRows(Stream stream) =>
        JsonSerializer.Deserialize<List<UserLevelRow>>(stream, SerializationOptions)!.ToDictionary(row => row.Level);

    private static Dictionary<long, StaminaItemMasterInfo> ReadStaminaItems(Stream stream) =>
        JsonSerializer.Deserialize<List<StaminaItemRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterStaminaItemId, row => new StaminaItemMasterInfo(row.MasterStaminaItemId, row.StaminaType, row.Value));

    private static Dictionary<(int StaminaType, int SortOrder), int> ReadStaminaGemPrices(Stream stream) =>
        JsonSerializer.Deserialize<List<StaminaProductRow>>(stream, SerializationOptions)!
            .ToDictionary(row => (row.StaminaType, row.SortOrder), row => row.Price);

    private static Dictionary<int, int> ReadUserLevels(Stream stream) =>
        JsonSerializer.Deserialize<List<UserLevelRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.Level, row => row.RequiredExp);

    private sealed record UserLevelRow
    {
        public int Level { get; init; }

        public int RequiredExp { get; init; }

        public int MaxStamina { get; init; }

        public int MaxStaminaEvent { get; init; }

        public int MaxFriendCount { get; init; }
    }

    private sealed record StaminaItemRow
    {
        public long MasterStaminaItemId { get; init; }

        public int StaminaType { get; init; }

        public int Value { get; init; }
    }

    private sealed record StaminaProductRow
    {
        public int StaminaType { get; init; }

        public int SortOrder { get; init; }

        public int Price { get; init; }
    }
}
