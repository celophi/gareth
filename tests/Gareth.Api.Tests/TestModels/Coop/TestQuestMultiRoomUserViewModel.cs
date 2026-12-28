namespace Gareth.Api.Tests.TestModels.Coop;

public sealed record TestQuestMultiRoomUserViewModel
{
    public required long UserId { get; init; }

    public required string UserName { get; init; }

    public required int UserLevel { get; init; }

    public required string UserComment { get; init; }

    public required long MasterUserTitleId { get; init; }

    public required long MasterCharacterId { get; init; }

    public required int CharacterRarity { get; init; }

    public required bool IsHost { get; init; }

    public required int GuestNumber { get; init; }

    public required bool IsFriend { get; init; }

    public required bool ExistsFriendApplication { get; init; }
}
