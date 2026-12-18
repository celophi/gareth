namespace Gareth.Domain.Equipments;

public sealed record EquipmentRecord(
    string EquipmentId,
    long MasterEquipmentId,
    int Rarity,
    int Level,
    int Exp,
    long MasterEquipmentMainOptionId,
    IReadOnlyList<EquipmentSubOption> SubOptions,
    string CharacterId,
    bool IsLocked,
    DateTimeOffset RegisteredAt)
{
    public EquipmentRecord WornBy(string characterId, bool isWorn) =>
        isWorn ? this with { CharacterId = characterId }
        : CharacterId == characterId ? this with { CharacterId = string.Empty }
        : this;

    public EquipmentRecord WithSubOption(EquipmentSubOption subOption) => this with
    {
        SubOptions = SubOptions.Any(owned => owned.MasterEquipmentSubOptionId == subOption.MasterEquipmentSubOptionId)
            ? [.. SubOptions.Select(owned => owned.MasterEquipmentSubOptionId == subOption.MasterEquipmentSubOptionId ? subOption : owned)]
            : [.. SubOptions, subOption],
    };
}
