using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Coop;

public sealed record CoopRoomHost(
    AccountNumber Number,
    string Name,
    int Level,
    long MasterUserTitleId,
    long MasterCharacterId,
    int CharacterLevel,
    int CharacterRarity);
