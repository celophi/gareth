using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Gifts;

public static class GiftChoices
{
    public const int MostSpiritCrystals = 1_000_000;

    public const int MostLucre = 10_000_000;

    public const int MostAlliesOrMemoryGems = 10;

    public static IReadOnlyList<GiftChoice> At(IMasterDataProvider masterDataProvider, DateTimeOffset now) =>
    [
        new GiftChoice(RewardType.Gem, 0, MostSpiritCrystals),
        new GiftChoice(RewardType.Point, Balances.LucrePointId, MostLucre),
        .. masterDataProvider.InventoryItems
            .Where(item => IsOut(item.Release, now))
            .Select(item => new GiftChoice(RewardType.Item, item.MasterItemId, item.MaxLimit)),
        .. ChoicesOf(RewardType.Character, masterDataProvider.ObtainableCharacters, now),
        .. ChoicesOf(RewardType.MemoryGem, masterDataProvider.ObtainableMemoryGems, now),
    ];

    private static IEnumerable<GiftChoice> ChoicesOf(RewardType rewardType, IEnumerable<ObtainableMasterInfo> obtainables, DateTimeOffset now) =>
        obtainables
            .Where(obtainable => IsOut(obtainable.Release, now))
            .Select(obtainable => new GiftChoice(rewardType, obtainable.MasterId, MostAlliesOrMemoryGems)
            {
                Name = obtainable.Name,
                Rarity = obtainable.Rarity,
            });

    private static bool IsOut(ReleaseWindow release, DateTimeOffset now) => GameRegion.All.All(region => release.HasOpenedBy(now, region));
}
