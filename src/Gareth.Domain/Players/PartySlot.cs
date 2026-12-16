namespace Gareth.Domain.Players;

public sealed record PartySlot(string MainCharacterId, string SubCharacterId, long MainScore, long SubScore);
