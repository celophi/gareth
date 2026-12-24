using Gareth.Domain.Players;

namespace Gareth.Domain.Coop;

public sealed record CoopMate(
    PlayerCard Card,
    bool IsHost,
    int Seat,
    long MasterCharacterId,
    int CharacterRarity,
    bool IsFriend,
    bool HasApplication);
