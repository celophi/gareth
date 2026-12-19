namespace Gareth.Domain.Providers;

public sealed record EquipmentResetMasterInfo(int RequiredItemAmount, int RequiredLucreValue)
{
    public const long HammerItemId = 1130001;
}
