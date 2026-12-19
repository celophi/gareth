using Gareth.Domain.Providers;

namespace Gareth.Domain.Equipments;

internal class EquipmentSubOptionService(IMasterDataProvider masterDataProvider, IRandomProvider randomProvider) : IEquipmentSubOptionService
{
    private const string MaxCountDefine = "EQUIPMENT_MAX_SUBOPTION_COUNT";

    public IReadOnlyList<EquipmentSubOption> RollInitial(int rarity, EquipmentMainOptionMasterInfo mainOption)
    {
        var candidates = masterDataProvider.EquipmentSubOptionsOf(rarity).Where(mainOption.AllowsBeside).ToList();
        var rate = randomProvider.PickWeighted(masterDataProvider.EquipmentSubOptionRatesOf(rarity), row => row.Rate);
        var count = Math.Min(rate?.OpenCount ?? 0, candidates.Count);
        var subOptions = new List<EquipmentSubOption>();

        while (subOptions.Count < count)
        {
            var subOption = randomProvider.Pick(candidates);
            candidates.Remove(subOption);
            subOptions.Add(RollNew(subOption, true));
        }

        return subOptions;
    }

    public EquipmentSubOption? Improve(EquipmentRecord equipment)
    {
        var known = masterDataProvider.EquipmentSubOptionsOf(equipment.Rarity);
        var unlockable = equipment.SubOptions.Count < masterDataProvider.DefineValueOf(MaxCountDefine)
            ? known.Where(subOption => CanUnlock(equipment, subOption)).ToList()
            : [];

        if (unlockable.Count > 0)
        {
            return RollNew(randomProvider.Pick(unlockable), false);
        }

        var improvable = equipment.SubOptions
            .Join(known, owned => owned.MasterEquipmentSubOptionId, row => row.MasterEquipmentSubOptionId, (Owned, Row) => (Owned, Row))
            .ToList();

        if (improvable.Count == 0)
        {
            return null;
        }

        var (subOption, masterInfo) = randomProvider.Pick(improvable);

        return subOption with
        {
            Value = subOption.Value + RollValue(masterInfo) - masterInfo.BaseValue,
            ValueUpCount = subOption.ValueUpCount + 1,
        };
    }

    public IReadOnlyList<EquipmentSubOption> Reset(EquipmentRecord equipment)
    {
        var known = masterDataProvider.EquipmentSubOptionsOf(equipment.Rarity);

        return
        [
            .. equipment.SubOptions
                .Where(subOption => subOption.IsDefault)
                .Select(subOption => known.FirstOrDefault(row => row.MasterEquipmentSubOptionId == subOption.MasterEquipmentSubOptionId) is { } row
                    ? RollNew(row, true)
                    : subOption with { ValueUpCount = 0 }),
        ];
    }

    private bool CanUnlock(EquipmentRecord equipment, EquipmentSubOptionMasterInfo subOption) =>
        equipment.SubOptions.All(owned => owned.MasterEquipmentSubOptionId != subOption.MasterEquipmentSubOptionId)
        && masterDataProvider.FindEquipmentMainOption(equipment.MasterEquipmentMainOptionId)?.AllowsBeside(subOption) != false;

    private EquipmentSubOption RollNew(EquipmentSubOptionMasterInfo subOption, bool isDefault)
    {
        var value = RollValue(subOption);

        return new EquipmentSubOption(subOption.MasterEquipmentSubOptionId, value, 0, isDefault, value == subOption.MaxValue);
    }

    private int RollValue(EquipmentSubOptionMasterInfo subOption)
    {
        var steps = (subOption.MaxValue - subOption.MinValue) / subOption.ValueStep;

        return subOption.MinValue + (randomProvider.NextInt(steps + 1) * subOption.ValueStep);
    }
}
