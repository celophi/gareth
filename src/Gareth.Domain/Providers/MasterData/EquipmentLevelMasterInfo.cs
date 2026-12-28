namespace Gareth.Domain.Providers.MasterData;

public sealed record EquipmentLevelMasterInfo(int Level, int RequiredExp, bool ImprovesSubOption, int Price, int RefineCost);
