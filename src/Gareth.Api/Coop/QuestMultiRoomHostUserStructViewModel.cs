using Gareth.Domain.Coop;

namespace Gareth.Api.Coop;

public sealed record QuestMultiRoomHostUserStructViewModel(
    long UserId,
    string UserName,
    int UserLevel,
    long MasterUserTitleId,
    long MasterCharacterId,
    int CharacterLevel,
    int CharacterRarity)
{
    public static QuestMultiRoomHostUserStructViewModel From(CoopRoomHost host) => new(
        Domain.Players.UserId.For(host.Number).Value,
        host.Name,
        host.Level,
        host.MasterUserTitleId,
        host.MasterCharacterId,
        host.CharacterLevel,
        host.CharacterRarity);
}
