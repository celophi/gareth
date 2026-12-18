namespace Gareth.Domain.Players;

public sealed record ManaBoard(string CharacterId, IReadOnlyList<long> UnlockedPanelIds);
