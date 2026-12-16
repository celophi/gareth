namespace Gareth.Domain.Players;

public sealed record QuestPartyMember(
    string CharacterId,
    long MasterCharacterId,
    int Exp,
    int Rarity,
    int Level,
    bool IsSupport = false,
    bool IsLinkLevelUp = false)
{
    public static QuestPartyMember Empty { get; } = new(string.Empty, 0, 0, 0, 0);
}
