using Gareth.Application.Gifts;
using Gareth.Domain.Gifts;
using Gareth.Domain.SharedKernel;
using Gareth.Shared;

namespace Gareth.Api.Admin;

public static class GiftMapping
{
    private static readonly Dictionary<GiftKind, RewardType> RewardTypes = new()
    {
        [GiftKind.SpiritCrystals] = RewardType.Gem,
        [GiftKind.Lucre] = RewardType.Point,
        [GiftKind.Item] = RewardType.Item,
        [GiftKind.Ally] = RewardType.Character,
        [GiftKind.MemoryGem] = RewardType.MemoryGem,
    };

    private static readonly Dictionary<RewardType, GiftKind> Kinds = RewardTypes.ToDictionary(pair => pair.Value, pair => pair.Key);

    private static readonly Dictionary<long, string> ReasonTexts = new()
    {
        [GiftReasons.ProductionTeam] = "Gift from EoM Production Team",
        [GiftReasons.Reward] = "Reward",
        [GiftReasons.IssueResolved] = "App issue resolution gift",
        [GiftReasons.MaintenanceCompleted] = "App maintenance completion gift",
    };

    public static OperatorGift ToGift(this GiftSending sending) =>
        new(RewardTypes[sending.Kind], sending.ItemId, sending.Count, sending.MasterReasonId);

    public static GiftDelivery ToSummary(this OperatorGiftDelivery delivery) => new(delivery.SentCount, delivery.MissedUserIds);

    public static GiftOptions ToOptions(this IReadOnlyList<GiftChoice> choices) =>
        new(
            [
                .. choices
                    .Select(choice => (Choice: choice, Kind: Kinds[choice.RewardType], Name: NameOf(choice)))
                    .OrderBy(named => named.Kind)
                    .ThenBy(named => named.Name.Position)
                    .ThenBy(named => named.Name.Name, StringComparer.Ordinal)
                    .Select(named => new GiftOption(
                        named.Kind, named.Choice.ItemId, named.Name.Name, named.Name.Category, named.Choice.MostAtOnce)),
            ],
            [.. GiftReasons.OfOperator.Select(reason => new GiftReasonOption(reason, ReasonTexts[reason]))]);

    private static InventoryItemName NameOf(GiftChoice choice) => choice.RewardType switch
    {
        RewardType.Gem => new InventoryItemName("Spirit Crystals", "Spirit Crystals", 0),
        RewardType.Point => new InventoryItemName("Lucre", "Lucre", 0),
        RewardType.Item => InventoryItemNames.Of(choice.ItemId),
        _ => new InventoryItemName(choice.Name ?? $"Number {choice.ItemId}", $"{choice.Rarity}★", -choice.Rarity),
    };
}
