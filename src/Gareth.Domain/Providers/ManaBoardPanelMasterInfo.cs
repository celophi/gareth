using Gareth.Domain.Inventories;

namespace Gareth.Domain.Providers;

public sealed record ManaBoardPanelMasterInfo(
    long MasterManaBoardPanelId,
    int RequiredRarity,
    int RequiredLevel,
    int StatusType,
    int SortOrder,
    IReadOnlyList<Balance> Materials);
