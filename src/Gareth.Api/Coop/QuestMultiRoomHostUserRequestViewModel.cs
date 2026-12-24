namespace Gareth.Api.Coop;

public sealed record QuestMultiRoomHostUserRequestViewModel(
    string? UserName,
    int? UserLevel,
    long? MasterUserTitleId,
    long? MasterCharacterId,
    int? CharacterLevel,
    int? CharacterRarity);
