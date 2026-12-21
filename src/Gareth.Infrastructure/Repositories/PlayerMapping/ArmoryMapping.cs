using Gareth.Domain.Equipments;
using Gareth.Domain.Players;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class ArmoryMapping
{
    public static PlayerDataModel WithArmory(this PlayerDataModel data, Player player) => data with
    {
        Equipments = [.. player.Equipments.Select(equipment => new EquipmentDataModel
        {
            EquipmentId = equipment.EquipmentId,
            MasterEquipmentId = equipment.MasterEquipmentId,
            Rarity = equipment.Rarity,
            Level = equipment.Level,
            Exp = equipment.Exp,
            MasterEquipmentMainOptionId = equipment.MasterEquipmentMainOptionId,
            SubOptions = [.. equipment.SubOptions.Select(subOption => new EquipmentSubOptionDataModel
            {
                MasterEquipmentSubOptionId = subOption.MasterEquipmentSubOptionId,
                Value = subOption.Value,
                ValueUpCount = subOption.ValueUpCount,
                IsDefault = subOption.IsDefault,
                IsHighStatus = subOption.IsHighStatus,
            })],
            CharacterId = equipment.CharacterId,
            IsLocked = equipment.IsLocked,
            RegisteredAt = equipment.RegisteredAt.ToUnixTimeSeconds(),
        })],
        EquipmentSequence = player.EquipmentSeq,
    };

    public static Armory ArmoryOf(PlayerDataModel data) => new(
        data.Equipments.Select(equipment => new EquipmentRecord(
            equipment.EquipmentId,
            equipment.MasterEquipmentId,
            equipment.Rarity,
            equipment.Level,
            equipment.Exp,
            equipment.MasterEquipmentMainOptionId,
            equipment.SubOptions.Select(subOption => new EquipmentSubOption(
                subOption.MasterEquipmentSubOptionId,
                subOption.Value,
                subOption.ValueUpCount,
                subOption.IsDefault,
                subOption.IsHighStatus)).ToList(),
            equipment.CharacterId,
            equipment.IsLocked,
            UnixTime.From(equipment.RegisteredAt))),
        data.EquipmentSequence);
}
