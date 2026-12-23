using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Parties;

public static class CombatPowerCalculator
{
    private const int RatioBase = 10_000;

    public static long Calculate(
        CharacterRecord character,
        IReadOnlyList<EquipmentRecord> equipments,
        MemoryGemRecord? memoryGem,
        IMasterDataProvider masterDataProvider)
    {
        var master = masterDataProvider.GetCharacter(character.MasterCharacterId);
        if (master is null)
        {
            return 0;
        }

        var status = masterDataProvider.FindCharacterStatus(master.MasterCharacterStatusId);
        if (status is null)
        {
            return 0;
        }

        var stats = BaseStats(character, master, status, masterDataProvider);
        AddStatusWater(stats, character, masterDataProvider);
        AddMemoryGem(stats, memoryGem, masterDataProvider);
        AddEquipment(stats, equipments, masterDataProvider);

        var magic = masterDataProvider.WeaponTypeOf(character.MasterWeaponId == 0 ? master.MasterWeaponId : character.MasterWeaponId)
            is 4 or 9;
        var weighted =
            stats[0] * Coefficient("PARTY_HP_COEFFICIENT", 4_000, masterDataProvider)
            + stats[1] * Coefficient("PARTY_MP_COEFFICIENT", 30_000, masterDataProvider)
            + stats[2] * Coefficient(magic ? "PARTY_PHY_ATK_COEFFICIENT_FOR_MAG" : "PARTY_PHY_ATK_COEFFICIENT_FOR_PHY",
                magic ? 10_000 : 12_000, masterDataProvider)
            + stats[3] * Coefficient("PARTY_PHY_DEF_COEFFICIENT", 12_000, masterDataProvider)
            + stats[4] * Coefficient(magic ? "PARTY_MAG_ATK_COEFFICIENT_FOR_MAG" : "PARTY_MAG_ATK_COEFFICIENT_FOR_PHY",
                magic ? 12_000 : 10_000, masterDataProvider)
            + stats[5] * Coefficient("PARTY_MAG_DEF_COEFFICIENT", 12_000, masterDataProvider)
            + stats[6] * Coefficient("PARTY_LUCK_COEFFICIENT", 50_000, masterDataProvider);

        return Math.Max(0, weighted / RatioBase);
    }

    private static long[] BaseStats(
        CharacterRecord character,
        CharacterMasterInfo master,
        CharacterStatusMasterInfo status,
        IMasterDataProvider masterDataProvider)
    {
        var maxRarity = (int)masterDataProvider.DefineValueOf(Defines.CharacterMaxRarity);
        if (maxRarity > 0 && character.Rarity > maxRarity
            && masterDataProvider.FindCharacterAwakingStatus(master.MasterCharacterAwakingStatusId) is { } awaking)
        {
            return Values(awaking);
        }

        var baseLevel = (int)masterDataProvider.DefineValueOf($"{Defines.CharacterMaxLevelOfRarity}{maxRarity}");
        var limitBreakLevel = baseLevel
            + (int)masterDataProvider.DefineValueOf(Defines.CharacterMaxLimitBreak)
            * (int)masterDataProvider.DefineValueOf(Defines.CharacterLimitBreakUpLevel);
        if (baseLevel < 2)
        {
            return Values(status.Min);
        }

        var stats = Values(status.Min);
        var maximum = Values(status.Max);
        var limitBreakMaximum = Values(status.LimitbreakMax);
        for (var index = 0; index < stats.Length; index++)
        {
            stats[index] = Interpolate(stats[index], maximum[index], character.Level, baseLevel);
            if (character.Level > baseLevel && limitBreakLevel > baseLevel)
            {
                stats[index] += Interpolate(0, limitBreakMaximum[index] - maximum[index],
                    character.Level - baseLevel + 1, limitBreakLevel - baseLevel + 1);
            }
        }

        foreach (var panel in masterDataProvider.ManaBoardPanelsOf(master.MasterCharacterId)
            .Where(panel => character.ManaBoardPanelIds.Contains(panel.MasterManaBoardPanelId)))
        {
            Add(stats, panel.RewardType, panel.RewardValue);
        }

        return stats;
    }

    private static void AddStatusWater(long[] stats, CharacterRecord character, IMasterDataProvider masterDataProvider)
    {
        foreach (var item in character.StatusItems)
        {
            if (masterDataProvider.FindStatusWaterItem(item.MasterId) is { } master)
            {
                Add(stats, master.StatusType, (long)item.Quantity * master.Value);
            }
        }
    }

    private static void AddMemoryGem(long[] stats, MemoryGemRecord? memoryGem, IMasterDataProvider masterDataProvider)
    {
        if (memoryGem is null)
        {
            return;
        }

        var master = masterDataProvider.FindMemoryGem(memoryGem.MasterMemoryGemId);
        var status = master is null ? null : masterDataProvider.FindMemoryGemStatus(master.MasterMemoryGemStatusId);
        if (master is null || status is null)
        {
            return;
        }

        var maxLimitBreak = (int)masterDataProvider.DefineValueOf("memorygem.max_limit_break");
        var maxLevel = masterDataProvider.MemoryGemMaxLevelOf(master.Rarity, maxLimitBreak);
        if (maxLevel < 2)
        {
            return;
        }

        var minimum = Values(status.Min);
        var maximum = Values(status.Max);
        var rarity = Values(masterDataProvider.FindMemoryGemRarityStatus(master.Rarity, memoryGem.Level) ?? CombatStats.Zero);
        for (var index = 0; index < stats.Length; index++)
        {
            stats[index] += Interpolate(minimum[index], maximum[index], memoryGem.Level, maxLevel) + rarity[index];
        }
    }

    private static void AddEquipment(
        long[] stats, IReadOnlyList<EquipmentRecord> equipments, IMasterDataProvider masterDataProvider)
    {
        var direct = new long[stats.Length];
        var ratio = new long[stats.Length];
        var setDirect = new long[stats.Length];
        var setRatio = new long[stats.Length];
        Dictionary<int, long> seriesByType = [];

        foreach (var equipment in equipments)
        {
            if (masterDataProvider.FindEquipment(equipment.MasterEquipmentId) is { } piece)
            {
                seriesByType[piece.EquipmentType] = piece.MasterEquipmentSeriesId;
            }

            if (masterDataProvider.FindEquipmentMainOption(equipment.MasterEquipmentMainOptionId) is { } mainOption)
            {
                var value = masterDataProvider.FindEquipmentMainOptionStatus(mainOption.MainOptionStatusGroupId, equipment.Level);
                AddBonus(direct, ratio, mainOption.EfficacyType, mainOption.EfficacyValueType, value);
            }

            var subOptions = masterDataProvider.EquipmentSubOptionsOf(equipment.Rarity);
            foreach (var owned in equipment.SubOptions)
            {
                if (subOptions.FirstOrDefault(option => option.MasterEquipmentSubOptionId == owned.MasterEquipmentSubOptionId) is { } option)
                {
                    AddBonus(direct, ratio, option.EfficacyType, option.EfficacyValueType, owned.Value);
                }
            }
        }

        AddSetBonus(seriesByType, 1, masterDataProvider, setDirect, setRatio);
        AddSetBonus(seriesByType, 4, masterDataProvider, setDirect, setRatio);

        for (var index = 0; index < stats.Length; index++)
        {
            var baseValue = stats[index];
            stats[index] += (long)MathF.Floor(direct[index] + (float)baseValue * ratio[index] / RatioBase);
            stats[index] += (long)MathF.Ceiling(setDirect[index] + (float)baseValue * setRatio[index] / RatioBase);
        }
    }

    private static void AddSetBonus(
        IReadOnlyDictionary<int, long> seriesByType,
        int firstType,
        IMasterDataProvider masterDataProvider,
        long[] direct,
        long[] ratio)
    {
        if (!seriesByType.TryGetValue(firstType, out var seriesId)
            || seriesId == 0
            || !seriesByType.TryGetValue(firstType + 1, out var secondId)
            || !seriesByType.TryGetValue(firstType + 2, out var thirdId)
            || seriesId != secondId
            || seriesId != thirdId
            || masterDataProvider.FindEquipmentSeries(seriesId) is not { } series)
        {
            return;
        }

        AddBonus(direct, ratio, series.EfficacyType, series.EfficacyValueType, series.Value);
    }

    private static void AddBonus(long[] direct, long[] ratio, int statusType, int valueType, int value)
    {
        if (statusType is not (>= 1 and <= 7) || value <= 0)
        {
            return;
        }

        if (valueType == 1)
        {
            direct[statusType - 1] += value;
        }
        else if (valueType == 2)
        {
            ratio[statusType - 1] += value - RatioBase;
        }
    }

    private static long Coefficient(string name, long fallback, IMasterDataProvider masterDataProvider)
    {
        var value = masterDataProvider.DefineValueOf(name);
        return value > 0 ? value : fallback;
    }

    private static long Interpolate(long minimum, long maximum, int level, int maxLevel) =>
        maxLevel < 2 ? minimum : minimum + (long)((float)(maximum - minimum) * (Math.Clamp(level, 1, maxLevel) - 1) / (maxLevel - 1));

    private static long[] Values(CombatStats stats) =>
        [stats.Hp, stats.Mp, stats.PhyAtk, stats.PhyDef, stats.MagAtk, stats.MagDef, stats.Luck];

    private static void Add(long[] stats, int statusType, long value)
    {
        if (statusType is >= 1 and <= 7)
        {
            stats[statusType - 1] += value;
        }
    }
}
