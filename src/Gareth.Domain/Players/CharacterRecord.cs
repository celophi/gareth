namespace Gareth.Domain.Players;

public sealed record CharacterRecord(
    string CharacterId,
    long MasterCharacterId,
    int Rarity,
    int Level,
    int Exp,
    long MasterWeaponId,
    DateTimeOffset RegisteredAt)
{
    public bool HasMasterCharacter(long masterCharacterId) => MasterCharacterId == masterCharacterId;
}
