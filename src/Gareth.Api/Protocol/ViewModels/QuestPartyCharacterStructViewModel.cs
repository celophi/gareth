using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record QuestPartyCharacterStructViewModel(
    string CharacterId,
    long MasterCharacterId,
    int Exp,
    int Rarity,
    int Level,
    bool IsSupport,
    bool IsLinkLevelUp)
{
    public static QuestPartyCharacterStructViewModel From(QuestPartyMember member) =>
        new(member.CharacterId, member.MasterCharacterId, member.Exp, member.Rarity, member.Level, member.IsSupport, member.IsLinkLevelUp);
}
