using Gareth.Domain.Inventories;

namespace Gareth.Domain.Providers.MasterData;

public sealed record ManaBoardPanelMasterInfo(
    long MasterManaBoardPanelId,
    int RequiredRarity,
    int RequiredLevel,
    int StatusType,
    int SortOrder,
    IReadOnlyList<Balance> Materials,
    int RewardValue = 0,
    int RewardType = 0);
