namespace Gareth.Domain.Providers.MasterData;

[Flags]
public enum EquipmentTypes
{
    None = 0,
    Head = 1 << 0,
    Body = 1 << 1,
    Arm = 1 << 2,
    Necklace = 1 << 3,
    Ring = 1 << 4,
    Special = 1 << 5,
    All = Head | Body | Arm | Necklace | Ring | Special,
}
