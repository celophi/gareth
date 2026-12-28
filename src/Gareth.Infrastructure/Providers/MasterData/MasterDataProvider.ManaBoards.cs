using System.Text.Json;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, CharacterManaBoardRow> manaBoardsByCharacter = Load("MasterCharacter.json", ReadManaBoardsByCharacter, options.Directory);
    private readonly Dictionary<long, int> manaBoardPanelGroups = Load("MasterManaBoard.json", ReadManaBoardPanelGroups, options.Directory);
    private readonly Dictionary<int, List<ManaBoardPanelRow>> manaBoardPanels = Load("MasterManaBoardPanel.json", ReadManaBoardPanels, options.Directory);

    private readonly Dictionary<long, int> manaBoardItemGemPrices = Load(
        "MasterManaBoardItem.json", stream => ReadItemColumn(stream, "MasterManaBoardItemId", "Value"), options.Directory);

    public IReadOnlyList<ManaBoardPanelMasterInfo> ManaBoardPanelsOf(long masterCharacterId) =>
        manaBoardsByCharacter.TryGetValue(masterCharacterId, out var character)
        && manaBoardPanelGroups.TryGetValue(character.MasterManaBoardId, out var panelGroup)
        && manaBoardPanels.TryGetValue(panelGroup, out var panels)
            ? [.. panels.Select(panel => new ManaBoardPanelMasterInfo(
                panel.MasterManaBoardPanelId,
                panel.RequiredRarity,
                panel.RequiredLevel,
                panel.StatusType,
                panel.SortOrder,
                panel.MaterialsFor(character.Attribute),
                panel.RewardValue,
                panel.RewardType))]
            : [];

    public int ManaBoardItemGemPriceOf(long masterItemId) => manaBoardItemGemPrices.GetValueOrDefault(masterItemId);

    private const long ElementMaterialBaseId = 1040000;

    private const int ElementMaterialStep = 1000;

    private const long CommonManaBoardMaterialId = 1049000;

    private static Dictionary<long, CharacterManaBoardRow> ReadManaBoardsByCharacter(Stream stream) =>
        JsonSerializer.Deserialize<List<CharacterManaBoardRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterCharacterId);

    private static Dictionary<long, int> ReadManaBoardPanelGroups(Stream stream) =>
        JsonSerializer.Deserialize<List<ManaBoardRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterManaBoardId, row => row.MasterManaBoardPanelGroupId);

    private static Dictionary<int, List<ManaBoardPanelRow>> ReadManaBoardPanels(Stream stream) =>
        JsonSerializer.Deserialize<List<ManaBoardPanelRow>>(stream, SerializationOptions)!
            .GroupBy(row => row.MasterManaBoardPanelGroupId)
            .ToDictionary(group => group.Key, group => group.ToList());

    private sealed record CharacterManaBoardRow
    {
        public long MasterCharacterId { get; init; }

        public long MasterManaBoardId { get; init; }

        public int Attribute { get; init; }
    }

    private sealed record ManaBoardRow
    {
        public long MasterManaBoardId { get; init; }

        public int MasterManaBoardPanelGroupId { get; init; }
    }

    private sealed record ManaBoardPanelRow
    {
        public long MasterManaBoardPanelId { get; init; }

        public int MasterManaBoardPanelGroupId { get; init; }

        public int RequiredRarity { get; init; }

        public int RequiredLevel { get; init; }

        public int StatusType { get; init; }

        public int SortOrder { get; init; }

        public int RewardValue { get; init; }

        public int RewardType { get; init; }

        public int RequiredItemAmount1 { get; init; }

        public int RequiredItemAmount2 { get; init; }

        public int RequiredItemAmount3 { get; init; }

        public int RequiredItemAmount4 { get; init; }

        public IReadOnlyList<Balance> MaterialsFor(int attribute) =>
        [
            .. new Balance[]
            {
                new(ElementMaterialOf(attribute, 1), RequiredItemAmount1),
                new(ElementMaterialOf(attribute, 2), RequiredItemAmount2),
                new(ElementMaterialOf(attribute, 3), RequiredItemAmount3),
                new(CommonManaBoardMaterialId, RequiredItemAmount4),
            }.Where(material => material.Quantity > 0),
        ];

        private static long ElementMaterialOf(int attribute, int grade) =>
            ElementMaterialBaseId + (attribute * ElementMaterialStep) + grade;
    }
}
