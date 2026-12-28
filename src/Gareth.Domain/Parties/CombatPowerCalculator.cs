using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Parties;

public static class CombatPowerCalculator
{
    private const int RatioBase = 10_000;
    private const int FlailWeaponType = 4;
    private const int StaffWeaponType = 9;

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
            is FlailWeaponType or StaffWeaponType;
        var weighted =
            stats[0] * masterDataProvider.DefineValueOf(Defines.PartyHpCoefficient)
            + stats[1] * masterDataProvider.DefineValueOf(Defines.PartyMpCoefficient)
            + stats[2] * masterDataProvider.DefineValueOf(magic ? Defines.PartyPhyAtkCoefficientForMag : Defines.PartyPhyAtkCoefficientForPhy)
            + stats[3] * masterDataProvider.DefineValueOf(Defines.PartyPhyDefCoefficient)
            + stats[4] * masterDataProvider.DefineValueOf(magic ? Defines.PartyMagAtkCoefficientForMag : Defines.PartyMagAtkCoefficientForPhy)
            + stats[5] * masterDataProvider.DefineValueOf(Defines.PartyMagDefCoefficient)
            + stats[6] * masterDataProvider.DefineValueOf(Defines.PartyLuckCoefficient);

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
        var level = Math.Clamp(character.Level, 1, Math.Max(baseLevel, limitBreakLevel));
        for (var index = 0; index < stats.Length; index++)
        {
            stats[index] += (long)((float)(maximum[index] - stats[index]) * (level - 1) / (baseLevel - 1));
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

        var maxLimitBreak = (int)masterDataProvider.DefineValueOf(Defines.MemoryGemMaxLimitBreak);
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
        var baseValues = stats.ToArray();
        var gear = new long[stats.Length];

        foreach (var equipment in equipments)
        {
            var direct = new long[stats.Length];
            var ratio = new long[stats.Length];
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

            for (var index = 0; index < stats.Length; index++)
            {
                gear[index] += FloorDivide(direct[index] * RatioBase + baseValues[index] * ratio[index], RatioBase);
            }
        }

        var sets = GearSets.Of(equipments, masterDataProvider);
        AddSetBonus(sets.ArmorSeriesId, masterDataProvider, baseValues, gear);
        AddSetBonus(sets.AccessorySeriesId, masterDataProvider, baseValues, gear);

        for (var index = 0; index < stats.Length; index++)
        {
            stats[index] += gear[index];
        }
    }

    private static long FloorDivide(long dividend, long divisor) =>
        (dividend / divisor) - ((dividend % divisor) < 0 ? 1 : 0);

    private static void AddSetBonus(long seriesId, IMasterDataProvider masterDataProvider, long[] baseValues, long[] gear)
    {
        if (seriesId == 0 || masterDataProvider.FindEquipmentSeries(seriesId) is not { } series)
        {
            return;
        }

        var direct = new long[gear.Length];
        var ratio = new long[gear.Length];
        AddBonus(direct, ratio, series.EfficacyType, series.EfficacyValueType, series.Value);
        for (var index = 0; index < gear.Length; index++)
        {
            gear[index] += (long)MathF.Ceiling(direct[index] + (float)baseValues[index] * ratio[index] / RatioBase);
        }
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
