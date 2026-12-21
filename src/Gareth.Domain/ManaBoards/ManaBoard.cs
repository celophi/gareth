namespace Gareth.Domain.ManaBoards;

public sealed record ManaBoard(string CharacterId, IReadOnlyList<long> UnlockedPanelIds);
