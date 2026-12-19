using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Domain.ManaBoards;

public sealed record ManaBoardUnlock(
    Player Player,
    CharacterRecord Character,
    IReadOnlyList<Balance> Items,
    IReadOnlyList<long> UnlockedPanelIds,
    int? Gems);
