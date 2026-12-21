namespace Gareth.Domain.Players;

public sealed record AbyssCharacterUse(string CharacterId, long MasterCharacterId, int UseCount);
