using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Equipments;

internal class EquipmentService(
    IPlayerService playerService,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    IEquipmentSubOptionService subOptionService) : IEquipmentService
{
    private const string MaxLevelDefine = "equipment.max_level_rarity_";

    private const string SellExpRatioDefine = "EQUIPMENT_SELL_GAIN_EXP_RATIO";

    private const int RatioBase = 10_000;

    public async Task<EquipmentChange> EquipAsync(string? userId, string characterId, IReadOnlyCollection<string> equipmentIds)
    {
        var player = await playerService.GetAsync(userId);
        var change = player.Equip(characterId, equipmentIds);
        await playerRepository.UpdateAsync(player);

        return change;
    }

    public async Task<EquipmentChange> SetWearersAsync(string? userId, IReadOnlyDictionary<string, string> characterIdsByEquipmentId)
    {
        var player = await playerService.GetAsync(userId);
        var change = player.SetWearers(characterIdsByEquipmentId);
        await playerRepository.UpdateAsync(player);

        return change;
    }

    public async Task<EquipmentRecord> SetLockAsync(string? userId, string equipmentId, bool isLocked)
    {
        var player = await playerService.GetAsync(userId);
        var equipment = player.SetEquipmentLock(equipmentId, isLocked);
        await playerRepository.UpdateAsync(player);

        return equipment;
    }

    public async Task<EquipmentUpgrade> UpgradeAsync(string? userId, string equipmentId, IReadOnlyCollection<Balance> stones)
    {
        var player = await playerService.GetAsync(userId);
        var before = player.EquipmentOf(equipmentId);
        var levels = LevelsOf(before.Rarity);

        if (before.Level >= levels.MaxLevel)
        {
            throw new GameException(GameErrorType.EquipmentLevelAtMaximum);
        }

        var exp = (int)Math.Min(levels.MaxExp, before.Exp + ExpOf(stones));
        var level = levels.LevelOf(exp);

        if (!player.Items.TrySpend(stones))
        {
            throw new GameException(GameErrorType.ItemsInsufficient);
        }

        if (!player.Points.TrySpend([new Balance(Balances.LucrePointId, levels.CostBetween(before.Exp, exp))]))
        {
            throw new GameException(GameErrorType.LucreInsufficient);
        }

        var (after, improved) = Improve(before with { Exp = exp, Level = level }, levels.ImprovementsBetween(before.Level, level));
        player.ReplaceEquipment(after);
        await playerRepository.UpdateAsync(player);

        return new EquipmentUpgrade(
            after,
            improved,
            [.. stones.Select(stone => stone.MasterId).Distinct().Select(player.Items.Of)],
            player.Points.Of(Balances.LucrePointId));
    }

    public async Task<EquipmentSale> SellAsync(string? userId, IReadOnlyCollection<string> equipmentIds)
    {
        var player = await playerService.GetAsync(userId);
        var sold = player.RemoveEquipments(equipmentIds);
        var stones = masterDataProvider.EquipmentExpItems.OrderByDescending(stone => stone.Exp).ToList();

        if (sold.Count > 0)
        {
            player.Points.Receive(sold.Select(equipment => new Balance(Balances.LucrePointId, PriceOf(equipment))));
            player.Items.Receive(StonesFor(sold, stones));
            await playerRepository.UpdateAsync(player);
        }

        return new EquipmentSale(
            [.. stones.Select(stone => player.Items.Of(stone.MasterItemId))],
            player.Points.Of(Balances.LucrePointId));
    }

    private (EquipmentRecord Equipment, IReadOnlyList<EquipmentSubOption> Improved) Improve(EquipmentRecord equipment, int times)
    {
        var improved = new List<EquipmentSubOption>();

        for (var i = 0; i < times; i++)
        {
            if (subOptionService.Improve(equipment) is { } subOption)
            {
                equipment = equipment.WithSubOption(subOption);
                improved.Add(subOption);
            }
        }

        return (equipment, improved);
    }

    private long ExpOf(IReadOnlyCollection<Balance> stones)
    {
        var expByItem = masterDataProvider.EquipmentExpItems.ToDictionary(stone => stone.MasterItemId, stone => stone.Exp);

        if (stones.Count == 0 || stones.Any(stone => stone.Quantity <= 0 || !expByItem.ContainsKey(stone.MasterId)))
        {
            throw new GameException(GameErrorType.UpgradeStonesInvalid);
        }

        return stones.Sum(stone => (long)stone.Quantity * expByItem[stone.MasterId]);
    }

    private int PriceOf(EquipmentRecord equipment) =>
        SellPriceOf(equipment).Price + LevelsOf(equipment.Rarity).At(equipment.Level).Price;

    private List<Balance> StonesFor(IReadOnlyList<EquipmentRecord> sold, IReadOnlyList<EquipmentExpItemMasterInfo> stones)
    {
        var exp = sold.Sum(equipment => (long)SellPriceOf(equipment).BaseExp + LevelsOf(equipment.Rarity).At(equipment.Level).RequiredExp);
        var remaining = exp * masterDataProvider.DefineValueOf(SellExpRatioDefine) / RatioBase;
        var received = new List<Balance>();

        foreach (var stone in stones)
        {
            received.Add(new Balance(stone.MasterItemId, (int)(remaining / stone.Exp)));
            remaining %= stone.Exp;
        }

        return received;
    }

    private EquipmentSellPriceMasterInfo SellPriceOf(EquipmentRecord equipment) =>
        masterDataProvider.FindEquipmentSellPrice(equipment.Rarity) ?? throw new GameException(GameErrorType.MasterDataMissing);

    private EquipmentLevels LevelsOf(int rarity)
    {
        var levels = new EquipmentLevels(masterDataProvider.EquipmentLevels, masterDataProvider.DefineValueOf($"{MaxLevelDefine}{rarity}"));

        return levels.IsEmpty ? throw new GameException(GameErrorType.MasterDataMissing) : levels;
    }
}
